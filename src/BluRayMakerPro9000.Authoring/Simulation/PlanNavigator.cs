using System.Globalization;
using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>
    /// Simulates a Blu-ray player's HDMV navigation for an <see cref="AuthoringPlan"/>: what the remote control does in
    /// the menus, which title and streams start, and where a title returns to.
    /// </summary>
    /// <remarks>
    /// <para>The navigator does not re-implement the action semantics: it compiles the plan exactly as
    /// <see cref="DiscBuilder"/> does (<see cref="DiscBuilder.ToNavigation"/> + <see cref="NavigationCompiler.Compile"/>)
    /// and executes the resulting movie objects and IG button commands in a small HDMV virtual machine (GPRs, PSRs,
    /// compare/skip, Goto, JumpObject, JumpTitle, PlayPL, PlayPLatMK, SetStream, SetButtonPage, EnableButton,
    /// DisableButton). A model of the IG graphics controller follows libbluray (graphics_controller.c): each menu or
    /// in-film display set starts on page 0 with every button overlap group (BOG) at its default button; the selection on
    /// a new page is the page default if valid, else PSR10 if it is the enabled button of a BOG, else the first BOG's
    /// enabled button; arrows follow the neighbor ids (a link to the button itself does not move); OK runs the selected
    /// button's commands; selecting an auto-action button runs it at once; SetButtonPage in a button ends its commands
    /// and is ignored when the page is current, or (button only) when the button is missing or already selected.</para>
    /// <para>Playback has no clock: <see cref="EndTitle"/> simulates a title reaching its end and
    /// <see cref="LoopMenuClip"/> a looping menu clip reaching its end. The in-film menu (ADR-0004) is a synthetic page
    /// with the plan's Idle and Menu buttons and the commands <see cref="Graphics.InFilmMenuGraphics"/> gives them.</para>
    /// <para>Not simulated: navigation timers, IG time-outs, sounds, effects, Resume, CallObject/CallTitle (they stop the
    /// simulation with an event; the compiler never emits them).</para>
    /// </remarks>
    public sealed class PlanNavigator
    {
        /// <summary>Most commands one step may run before the navigator reports an endless loop.</summary>
        public const int MaxCommandsPerStep = 100_000;

        private const uint NoButton = 0xFFFF;
        private const int PsrIgStream = 0;
        private const int PsrAudio = 1;
        private const int PsrPg = 2;
        private const int PsrAngle = 3;
        private const int PsrTitle = 4;
        private const int PsrChapter = 5;
        private const int PsrPlaylist = 6;
        private const int PsrButton = 10;
        private const int PsrPage = 11;
        private const int MaxAutoActionDepth = 64;

        private readonly DiscNavigation _navigation;
        private readonly IReadOnlyList<IReadOnlyList<SimPage>> _menuPages;
        private readonly IReadOnlyList<SimPage>? _inFilmPages;
        private readonly Dictionary<int, int> _menuByPlaylist = [];
        private readonly Dictionary<int, int> _titleByPlaylist = [];
        private readonly uint[] _gpr = new uint[4096];
        private readonly uint[] _psr = new uint[128];

        private List<NavigationEvent> _events = [];
        private PlayerMode _mode = PlayerMode.NotStarted;
        private int _suspendedObject = -1;
        private int _resumePc;
        private int? _menuIndex;
        private int? _titleIndex;
        private int _startChapter;
        private IReadOnlyList<SimPage>? _pages;
        private SimPage? _page;
        private int[] _bogEnabled = [];
        private int? _activated;
        private int _commandBudget;
        private int _autoDepth;

        /// <summary>Compiles <paramref name="plan"/> and prepares the simulation (call <see cref="Start"/> next).</summary>
        /// <exception cref="InvalidDataException">The plan does not compile (the message says why).</exception>
        public PlanNavigator(AuthoringPlan plan)
        {
            ArgumentNullException.ThrowIfNull(plan);
            Plan = plan;
            try
            {
                _navigation = DiscBuilder.ToNavigation(plan);
                Compiled = NavigationCompiler.Compile(_navigation);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidDataException or OverflowException or NotSupportedException)
            {
                throw new InvalidDataException($"The plan does not compile: {exception.Message}", exception);
            }

            for (int m = 0; m < _navigation.Menus.Count; m++)
            {
                _menuByPlaylist[_navigation.Menus[m].PlaylistNumber] = m;
            }

            for (int t = 0; t < _navigation.Titles.Count; t++)
            {
                _titleByPlaylist[_navigation.Titles[t].PlaylistNumber] = t;
            }

            _menuPages = plan.Menus.Select(menu => (IReadOnlyList<SimPage>)menu.Pages
                .Select(page => SimPage.FromPlan(page, Compiled.ButtonCommands)).ToList()).ToList();
            if (plan.InFilmMenu is PlanInFilmMenu inFilm)
            {
                SimButton idle = new(inFilm.IdleButton, "in-film Idle", inFilm.MenuButton, inFilm.MenuButton, inFilm.MenuButton, inFilm.MenuButton,
                    false, null, false, [], null);
                SimButton menu = new(inFilm.MenuButton, "in-film Menu", inFilm.IdleButton, inFilm.IdleButton, inFilm.IdleButton, inFilm.IdleButton,
                    false, null, false, NavigationCompiler.ReturnToMenuCommands(), null);
                _inFilmPages = [SimPage.Create(0, (int)NoButton, [idle, menu])];
            }

            ResetRegisters();
        }

        /// <summary>Raised after every step (<see cref="Start"/>, <see cref="Press"/>, <see cref="Click"/>, <see cref="EndTitle"/>, <see cref="LoopMenuClip"/>).</summary>
        public event EventHandler<NavigationStep>? StepCompleted;

        /// <summary>Gets the simulated plan.</summary>
        public AuthoringPlan Plan { get; }

        /// <summary>Gets the compiled navigation the simulation executes.</summary>
        public CompiledNavigation Compiled { get; }

        /// <summary>Gets what the player is doing.</summary>
        public PlayerMode Mode => _mode;

        /// <summary>Gets the current state.</summary>
        public NavigatorSnapshot State => Snapshot();

        /// <summary>Gets the menu shown, or null outside menu mode.</summary>
        public PlanMenu? CurrentMenu => _mode == PlayerMode.Menu && _menuIndex is int m ? Plan.Menus[m] : null;

        /// <summary>Gets the page shown, or null outside menu mode.</summary>
        public PlanPage? CurrentPage => CurrentMenu?.Pages.FirstOrDefault(p => p.Id == _page?.Id);

        /// <summary>Gets the buttons of the current menu page that are drawn (enabled in their overlap group), in plan order.</summary>
        public IReadOnlyList<PlanButton> VisibleButtons
        {
            get
            {
                if (_mode != PlayerMode.Menu || _page is null)
                {
                    return [];
                }

                return _page.Buttons.Where(b => b.Source is not null && IsEnabled(b.Id)).Select(b => b.Source!).ToList();
            }
        }

        /// <summary>Returns general-purpose register <paramref name="register"/> (0-4095).</summary>
        public uint GetRegister(int register)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(register, 4095);
            return _gpr[register];
        }

        /// <summary>Returns player status register <paramref name="register"/> (0-127), e.g. 10 = selected button.</summary>
        public uint GetPlayerStatusRegister(int register)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(register);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(register, 127);
            return _psr[register];
        }

        /// <summary>Returns how a button of the current page (menu page or in-film menu) is drawn.</summary>
        public ButtonDisplayState GetButtonState(int buttonId)
        {
            if (_page is null || !_page.TryFind(buttonId, out _, out _) || !IsEnabled(buttonId))
            {
                return ButtonDisplayState.Hidden;
            }

            if (_activated == buttonId)
            {
                return ButtonDisplayState.Activated;
            }

            return _psr[PsrButton] == (uint)buttonId ? ButtonDisplayState.Selected : ButtonDisplayState.Normal;
        }

        /// <summary>
        /// Inserts the disc: resets every register and runs FirstPlay, which (in a compiled plan) jumps to the TopMenu
        /// object and shows the top menu. Calling it again restarts the simulation.
        /// </summary>
        public NavigationStep Start()
        {
            Begin();
            ResetRegisters();
            _mode = PlayerMode.Stopped;
            _pages = null;
            _page = null;
            _menuIndex = null;
            _titleIndex = null;
            _psr[PsrTitle] = 0xFFFF;
            RunObject(Compiled.Index.FirstPlay.MovieObjectId, 0);
            return Finish("Start", null);
        }

        /// <summary>Presses a remote-control key.</summary>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> was not called.</exception>
        public NavigationStep Press(RemoteKey key)
        {
            EnsureStarted();
            Begin();
            string? reason = key switch
            {
                RemoteKey.Up or RemoteKey.Down or RemoteKey.Left or RemoteKey.Right => MoveSelection(key),
                RemoteKey.Ok => ActivateSelected(),
                RemoteKey.TopMenu => MenuCall(),
                RemoteKey.PopUpMenu => "The disc has no pop-up menu: its interactive graphics are always-on (ADR-0004), so the Pop-up Menu key does nothing.",
                RemoteKey.Back => "HDMV discs never receive the Back key.",
                _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown key."),
            };
            return Finish($"Press {key}", reason);
        }

        /// <summary>Simulates the playing title reaching its end: its movie object continues after PlayPL.</summary>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> was not called.</exception>
        public NavigationStep EndTitle()
        {
            EnsureStarted();
            Begin();
            string? reason = null;
            if (_mode != PlayerMode.Title || _titleIndex is not int t)
            {
                reason = "No title is playing.";
            }
            else
            {
                Add(NavigationEventKind.TitleEnded, $"Title {t + 1} ({Plan.Titles[t].Id}) reached its end.", titleNumber: t + 1);
                LeaveGraphics();
                RunObject(_suspendedObject, _resumePc);
            }

            return Finish("End of title", reason);
        }

        /// <summary>
        /// Simulates the menu clip reaching its end: its movie object loops (plays the clip again, which shows page 0
        /// again and, in a menu with page restore, brings the stored page back). A still menu never loops.
        /// </summary>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> was not called.</exception>
        public NavigationStep LoopMenuClip()
        {
            EnsureStarted();
            Begin();
            string? reason = null;
            if (_mode != PlayerMode.Menu || _menuIndex is not int m)
            {
                reason = "No menu is playing.";
            }
            else if (Plan.Menus[m].Still)
            {
                reason = $"Menu {Plan.Menus[m].Id} is a still: it holds its last picture and never loops.";
            }
            else
            {
                Add(NavigationEventKind.MenuLooped, $"The clip of menu {Plan.Menus[m].Id} ended; its movie object loops it.", menuIndex: m);
                LeaveGraphics();
                RunObject(_suspendedObject, _resumePc);
            }

            return Finish("Menu clip loop", reason);
        }

        /// <summary>
        /// Clicks a button of the current page with a pointer, as libbluray's mouse select followed by a mouse
        /// activate: the button is selected (an auto-action button runs on selection, as with the arrows) and, if it is
        /// still the selected button of the same page afterwards, activated as with OK.
        /// </summary>
        /// <param name="buttonId">The button clicked.</param>
        /// <exception cref="InvalidOperationException"><see cref="Start"/> was not called.</exception>
        public NavigationStep Click(int buttonId)
        {
            EnsureStarted();
            Begin();
            string? reason = ClickButton(buttonId);
            return Finish($"Click button {buttonId}", reason);
        }

        // ---- keys ----

        private string? ClickButton(int buttonId)
        {
            if (_page is null)
            {
                return NoGraphicsReason();
            }

            if (!_page.TryFind(buttonId, out SimButton? button, out _))
            {
                return $"Button {buttonId} is not on page {_page.Id}.";
            }

            if (!IsEnabled(buttonId))
            {
                return $"Button {buttonId} ({button!.Name}) is hidden in its overlap group.";
            }

            SimPage page = _page;
            Select(button!, init: false);
            if (!button!.AutoAction && ReferenceEquals(_page, page) && _psr[PsrButton] == (uint)buttonId)
            {
                ActivateButton(button, automatic: false);
            }

            return null;
        }

        private string? MoveSelection(RemoteKey key)
        {
            if (_page is null)
            {
                return NoGraphicsReason();
            }

            SimButton? current = SelectedButton();
            if (current is null)
            {
                return "No button is selected.";
            }

            int target = key switch
            {
                RemoteKey.Up => current.Up,
                RemoteKey.Down => current.Down,
                RemoteKey.Left => current.Left,
                _ => current.Right,
            };
            if (target == current.Id)
            {
                return $"Button {current.Id} ({current.Name}) has no {key} neighbor (the link points at itself).";
            }

            if (!_page.TryFind(target, out SimButton? next, out _))
            {
                return $"Button {current.Id} ({current.Name}): {key} neighbor {target} is not on page {_page.Id}; the selection stays (libbluray would write the id to PSR10 and highlight nothing; PlanValidator reports the link).";
            }

            if (!IsEnabled(target))
            {
                return $"Button {current.Id} ({current.Name}): {key} neighbor {target} is hidden in its overlap group.";
            }

            Select(next!, init: false);
            return null;
        }

        private string? ActivateSelected()
        {
            if (_page is null)
            {
                return NoGraphicsReason();
            }

            SimButton? button = SelectedButton();
            if (button is null)
            {
                return "No button is selected.";
            }

            ActivateButton(button, automatic: false);
            return null;
        }

        private string? MenuCall()
        {
            if (_suspendedObject >= 0 && Compiled.MovieObjects[_suspendedObject].MenuCallMask)
            {
                return $"Menu Call is masked while movie object {_suspendedObject} runs.";
            }

            if (Compiled.Index.TopMenu.MovieObjectId == BdmvFormat.NoObject)
            {
                return "The disc has no TopMenu object.";
            }

            if (_mode == PlayerMode.Title && _titleIndex is int t)
            {
                Add(NavigationEventKind.TitleLeft, $"Title {t + 1} ({Plan.Titles[t].Id}) left with the Top Menu key.", titleNumber: t + 1);
            }

            LeaveGraphics();
            _psr[PsrTitle] = 0;
            RunObject(Compiled.Index.TopMenu.MovieObjectId, 0);
            return null;
        }

        private string NoGraphicsReason() => _mode switch
        {
            PlayerMode.Title => "The title has no interactive graphics (the plan has no in-film menu).",
            PlayerMode.Stopped => "The player is stopped.",
            _ => "No interactive graphics are shown.",
        };

        // ---- movie objects ----

        private void RunObject(int objectId, int pc)
        {
            while (true)
            {
                if (objectId < 0 || objectId >= Compiled.MovieObjects.Count)
                {
                    Stop($"Movie object {objectId} does not exist.");
                    return;
                }

                IReadOnlyList<HdmvCommand> commands = Compiled.MovieObjects[objectId].Commands;
                _suspendedObject = objectId;
                if (pc >= commands.Count)
                {
                    Stop($"Movie object {objectId} ran off its end; the player stops.");
                    return;
                }

                Tick();
                HdmvCommand command = commands[pc];
                switch (command.Group)
                {
                    case 0 when command.SubGroup == 0:
                        if (command.BranchOption == 1)
                        {
                            pc = (int)Read(command.Destination);
                        }
                        else if (command.BranchOption == 2)
                        {
                            Stop($"Movie object {objectId} hit Break; the player stops.");
                            return;
                        }
                        else
                        {
                            pc++;
                        }

                        break;
                    case 0 when command.SubGroup == 1:
                        if (command.BranchOption == 0)
                        {
                            objectId = (int)Read(command.Destination);
                            pc = 0;
                        }
                        else if (command.BranchOption == 1)
                        {
                            int? target = TitleObject(Read(command.Destination));
                            if (target is null)
                            {
                                return;
                            }

                            objectId = target.Value;
                            pc = 0;
                        }
                        else
                        {
                            Stop($"Movie object {objectId} uses an unsupported jump (option {command.BranchOption}: CallObject, CallTitle or Resume).");
                            return;
                        }

                        break;
                    case 0 when command.SubGroup == 2:
                        if (command.BranchOption is 0 or 1 or 2)
                        {
                            uint playlist = Read(command.Destination);
                            uint mark = command.BranchOption == 2 ? Read(command.Source) : 0;
                            _suspendedObject = objectId;
                            _resumePc = pc + 1;
                            StartPlaylist((int)playlist, mark);
                            return;
                        }

                        pc++;
                        break;
                    case 1:
                        pc += Compare(command) ? 1 : 2;
                        break;
                    case 2 when command.SubGroup == 0:
                        Arithmetic(command);
                        pc++;
                        break;
                    case 2 when command.SubGroup == 1:
                        if (command.SetOption == 1)
                        {
                            SetStream(command);
                        }
                        else if (command.SetOption == 3)
                        {
                            // In a movie object SetButtonPage only writes PSR10 / PSR11 (hdmv_vm.c _set_button_page).
                            uint op1 = ReadButtonPageOperand(command.Destination);
                            uint op2 = ReadButtonPageOperand(command.Source);
                            if ((op1 & 0x80000000u) != 0)
                            {
                                _psr[PsrButton] = op1 & 0xFFFF;
                            }

                            if ((op2 & 0x80000000u) != 0)
                            {
                                _psr[PsrPage] = op2 & 0xFF;
                            }
                        }

                        pc++;
                        break;
                    default:
                        pc++;
                        break;
                }
            }
        }

        private int? TitleObject(uint title)
        {
            if (title == 0)
            {
                _psr[PsrTitle] = 0;
                return Compiled.Index.TopMenu.MovieObjectId;
            }

            if (title > Compiled.Index.Titles.Count)
            {
                Stop($"JumpTitle {title}: the disc has no such title.");
                return null;
            }

            _psr[PsrTitle] = title;
            return Compiled.Index.Titles[(int)title - 1].MovieObjectId;
        }

        private void StartPlaylist(int playlist, uint mark)
        {
            _psr[PsrPlaylist] = (uint)playlist;
            if (_menuByPlaylist.TryGetValue(playlist, out int m))
            {
                _mode = PlayerMode.Menu;
                _menuIndex = m;
                _titleIndex = null;
                Add(NavigationEventKind.MenuStarted, $"Menu {m} ({Plan.Menus[m].Id}) starts (playlist {playlist:D5}).", menuIndex: m, pageId: 0);
                InitGraphics(_menuPages[m]);
                return;
            }

            if (_titleByPlaylist.TryGetValue(playlist, out int t))
            {
                _mode = PlayerMode.Title;
                _titleIndex = t;
                _menuIndex = null;
                int markIndex = _navigation.Titles[t].ChapterMarkIndexes.ToList().IndexOf((int)mark);
                _startChapter = markIndex < 0 ? 1 : markIndex + 1;
                _psr[PsrChapter] = (uint)_startChapter;
                PlaybackState playback = Playback(t);
                string subtitles = playback.SubtitleStream is int pg ? $"subtitle stream {pg}" : "subtitles off";
                Add(NavigationEventKind.TitleStarted,
                    string.Create(CultureInfo.InvariantCulture,
                        $"Title {t + 1} ({Plan.Titles[t].Id}) starts at chapter {_startChapter} with audio stream {playback.AudioStream?.ToString(CultureInfo.InvariantCulture) ?? "(none)"} and {subtitles}."),
                    titleNumber: t + 1);
                if (_inFilmPages is not null)
                {
                    InitGraphics(_inFilmPages);
                }
                else
                {
                    LeaveGraphics();
                }

                return;
            }

            Stop($"PlayPL {playlist:D5}: the disc has no such playlist.");
        }

        private void Stop(string why)
        {
            _mode = PlayerMode.Stopped;
            LeaveGraphics();
            Add(NavigationEventKind.PlaybackStopped, why);
        }

        // ---- graphics controller ----

        private void InitGraphics(IReadOnlyList<SimPage> pages)
        {
            // GC_CTRL_INIT_MENU: every decoded display set shows page 0 with the BOG defaults and selects again.
            _pages = pages;
            SimPage? page0 = pages.FirstOrDefault(p => p.Id == 0);
            if (page0 is null)
            {
                LeaveGraphics();
                return;
            }

            ShowPage(page0);
            SelectOnArrival(init: true);
        }

        private void LeaveGraphics()
        {
            _pages = null;
            _page = null;
            _bogEnabled = [];
            _activated = null;
        }

        private void ShowPage(SimPage page)
        {
            _page = page;
            _psr[PsrPage] = (uint)page.Id;
            _bogEnabled = page.Bogs.Select(b => b.DefaultValid).ToArray();
            _activated = null;
        }

        private void SelectOnArrival(bool init)
        {
            SimPage page = _page!;
            int id = FindSelectedButtonId(page);
            if (id == (int)NoButton || !page.TryFind(id, out SimButton? button, out _))
            {
                _psr[PsrButton] = NoButton;
                return;
            }

            Select(button!, init);
        }

        private int FindSelectedButtonId(SimPage page)
        {
            // libbluray _find_selected_button_id: page default, else PSR10 if a BOG's enabled button, else the first
            // BOG's enabled button.
            if (page.DefaultButton != (int)NoButton && page.TryFind(page.DefaultButton, out _, out _) && IsEnabled(page.DefaultButton))
            {
                return page.DefaultButton;
            }

            int psr10 = (int)_psr[PsrButton];
            if (_bogEnabled.Contains(psr10) && page.TryFind(psr10, out _, out _))
            {
                return psr10;
            }

            foreach (int enabled in _bogEnabled)
            {
                if (page.TryFind(enabled, out _, out _))
                {
                    return enabled;
                }
            }

            return (int)NoButton;
        }

        private void Select(SimButton button, bool init)
        {
            bool changed = _psr[PsrButton] != (uint)button.Id;
            _psr[PsrButton] = (uint)button.Id;
            if (changed || init)
            {
                Add(NavigationEventKind.ButtonSelected, $"Button {button.Id} ({button.Name}) is selected on page {_page!.Id}.",
                    buttonId: button.Id, menuIndex: _mode == PlayerMode.Menu ? _menuIndex : null, pageId: _page.Id);
            }

            if (button.AutoAction)
            {
                ActivateButton(button, automatic: true);
            }
        }

        private void ActivateButton(SimButton button, bool automatic)
        {
            if (++_autoDepth > MaxAutoActionDepth)
            {
                throw new InvalidOperationException($"Auto-action buttons activate each other endlessly (at button {button.Id}).");
            }

            try
            {
                _activated = button.Id;
                Add(NavigationEventKind.ButtonActivated,
                    automatic ? $"Auto-action button {button.Id} ({button.Name}) runs." : $"Button {button.Id} ({button.Name}) is activated.",
                    buttonId: button.Id, menuIndex: _mode == PlayerMode.Menu ? _menuIndex : null, pageId: _page?.Id);
                RunButtonCommands(button.Commands);
            }
            finally
            {
                _autoDepth--;
            }
        }

        private void RunButtonCommands(IReadOnlyList<HdmvCommand> commands)
        {
            int pc = 0;
            while (pc < commands.Count)
            {
                Tick();
                HdmvCommand command = commands[pc];
                switch (command.Group)
                {
                    case 0 when command.SubGroup == 0:
                        if (command.BranchOption == 1)
                        {
                            pc = (int)Read(command.Destination);
                        }
                        else if (command.BranchOption == 2)
                        {
                            return;
                        }
                        else
                        {
                            pc++;
                        }

                        break;
                    case 0 when command.SubGroup == 1:
                        LeaveFromButton();
                        if (command.BranchOption == 0)
                        {
                            RunObject((int)Read(command.Destination), 0);
                        }
                        else if (command.BranchOption == 1)
                        {
                            int? target = TitleObject(Read(command.Destination));
                            if (target is int objectId)
                            {
                                RunObject(objectId, 0);
                            }
                        }
                        else
                        {
                            Stop($"A button uses an unsupported jump (option {command.BranchOption}: CallObject, CallTitle or Resume).");
                        }

                        return;
                    case 0 when command.SubGroup == 2:
                        if (command.BranchOption == 3)
                        {
                            // TerminatePL: the playlist ends and the movie object that played it continues.
                            LeaveFromButton();
                            RunObject(_suspendedObject, _resumePc);
                            return;
                        }

                        Add(NavigationEventKind.CommandIgnored, "A play command in a button command list is rejected (libbluray hdmv_vm.c).");
                        pc++;
                        break;
                    case 1:
                        pc += Compare(command) ? 1 : 2;
                        break;
                    case 2 when command.SubGroup == 0:
                        Arithmetic(command);
                        pc++;
                        break;
                    case 2 when command.SubGroup == 1:
                        switch (command.SetOption)
                        {
                            case 1:
                                SetStream(command);
                                break;
                            case 3:
                                // SetButtonPage ends an IG command list (hdmv_vm.c _set_button_page).
                                ApplySetButtonPage(ReadButtonPageOperand(command.Destination), ReadButtonPageOperand(command.Source));
                                return;
                            case 4:
                                EnableButton((int)Read(command.Destination));
                                break;
                            case 5:
                                DisableButton((int)Read(command.Destination));
                                break;
                        }

                        pc++;
                        break;
                    default:
                        pc++;
                        break;
                }
            }
        }

        private void LeaveFromButton()
        {
            if (_mode == PlayerMode.Title && _titleIndex is int t)
            {
                Add(NavigationEventKind.TitleLeft, $"Title {t + 1} ({Plan.Titles[t].Id}) left through the in-film menu.", titleNumber: t + 1);
            }

            LeaveGraphics();
        }

        private void ApplySetButtonPage(uint op1, uint op2)
        {
            SimPage current = _page!;
            bool pageFlag = (op2 & 0x80000000u) != 0;
            bool buttonFlag = (op1 & 0x80000000u) != 0;
            int pageId = (int)(op2 & 0xFF);
            int buttonId = (int)(op1 & 0xFFFF);
            if (pageFlag)
            {
                if (pageId == current.Id)
                {
                    Add(NavigationEventKind.CommandIgnored, $"SetButtonPage to page {pageId} is ignored: it is the current page.", pageId: pageId);
                    return;
                }

                SimPage? target = _pages!.FirstOrDefault(p => p.Id == pageId);
                if (target is null)
                {
                    Add(NavigationEventKind.CommandIgnored, $"SetButtonPage to page {pageId} is ignored: the menu has no such page.", pageId: pageId);
                    return;
                }

                ShowPage(target);
                Add(NavigationEventKind.PageShown, $"Page {pageId} is shown.", menuIndex: _mode == PlayerMode.Menu ? _menuIndex : null, pageId: pageId);
                if (buttonFlag && target.TryFind(buttonId, out SimButton? chosen, out _))
                {
                    Select(chosen!, init: true);
                }
                else
                {
                    SelectOnArrival(init: true);
                }

                return;
            }

            if (!buttonFlag)
            {
                return;
            }

            if (!current.TryFind(buttonId, out SimButton? button, out _))
            {
                Add(NavigationEventKind.CommandIgnored, $"SetButtonPage to button {buttonId} is ignored: it is not on page {current.Id}.", buttonId: buttonId);
                return;
            }

            if (_psr[PsrButton] == (uint)buttonId)
            {
                return;
            }

            Select(button!, init: false);
        }

        private void EnableButton(int buttonId)
        {
            if (_page is null || !_page.TryFind(buttonId, out _, out int bog))
            {
                Add(NavigationEventKind.CommandIgnored, $"EnableButton {buttonId} is ignored: the button is not on the current page.", buttonId: buttonId);
                return;
            }

            if (_bogEnabled[bog] != buttonId)
            {
                _bogEnabled[bog] = buttonId;
                Add(NavigationEventKind.ButtonEnabled, $"Button {buttonId} is enabled (shown in its overlap group).", buttonId: buttonId, pageId: _page.Id);
            }
        }

        private void DisableButton(int buttonId)
        {
            if (_page is null || !_page.TryFind(buttonId, out _, out int bog) || _bogEnabled[bog] != buttonId)
            {
                return;
            }

            _bogEnabled[bog] = (int)NoButton;
            if (_psr[PsrButton] == (uint)buttonId)
            {
                _psr[PsrButton] = NoButton;
            }

            Add(NavigationEventKind.ButtonDisabled, $"Button {buttonId} is disabled.", buttonId: buttonId, pageId: _page.Id);
        }

        private SimButton? SelectedButton()
        {
            int id = (int)_psr[PsrButton];
            return _page is not null && _page.TryFind(id, out SimButton? button, out _) && IsEnabled(id) ? button : null;
        }

        private bool IsEnabled(int buttonId) => _bogEnabled.Contains(buttonId);

        // ---- registers and commands ----

        private void ResetRegisters()
        {
            Array.Clear(_gpr);
            Array.Clear(_psr);
            _psr[PsrIgStream] = 1;
            _psr[PsrAudio] = 0xFF;
            _psr[PsrPg] = 0x0FFF0FFF;
            _psr[PsrAngle] = 1;
            _psr[PsrTitle] = 0xFFFF;
            _psr[PsrChapter] = 0xFFFF;
            _psr[PsrButton] = NoButton;
        }

        private uint Read(HdmvOperand operand)
        {
            if (operand.IsImmediate)
            {
                return operand.Value;
            }

            return (operand.Value & 0x80000000u) != 0 ? _psr[operand.Value & 0x7F] : _gpr[operand.Value & 0xFFF];
        }

        private uint ReadButtonPageOperand(HdmvOperand operand)
        {
            // libbluray _read_setbuttonpage_reg: register mode keeps the two flag bits and reads the value from the GPR.
            return operand.IsImmediate ? operand.Value : (operand.Value & 0xC0000000u) | (_gpr[operand.Value & 0xFFF] & 0x3FFFFFFFu);
        }

        private void Write(HdmvOperand destination, uint value)
        {
            if (destination.IsImmediate || (destination.Value & 0x80000000u) != 0)
            {
                return;
            }

            int register = (int)(destination.Value & 0xFFF);
            if (_gpr[register] != value)
            {
                _gpr[register] = value;
                Add(NavigationEventKind.RegisterChanged, string.Create(CultureInfo.InvariantCulture, $"r{register} = {value}."), register: register, value: value);
            }
        }

        private bool Compare(HdmvCommand command)
        {
            uint a = Read(command.Destination);
            uint b = Read(command.Source);
            return command.CompareOption switch
            {
                1 => (a & b) == b,
                2 => a == b,
                3 => a != b,
                4 => a >= b,
                5 => a > b,
                6 => a <= b,
                7 => a < b,
                _ => false,
            };
        }

        private void Arithmetic(HdmvCommand command)
        {
            uint a = Read(command.Destination);
            uint b = Read(command.Source);
            switch (command.SetOption)
            {
                case 2:
                    Write(command.Source, a);
                    Write(command.Destination, b);
                    return;
                case 6 when b == 0:
                case 7 when b == 0:
                    return;
            }

            uint result = command.SetOption switch
            {
                1 => b,
                3 => (uint)Math.Min((ulong)a + b, uint.MaxValue),
                4 => a > b ? a - b : 0,
                5 => (uint)Math.Min((ulong)a * b, uint.MaxValue),
                6 => a / b,
                7 => a % b,
                8 => 1, // Random: deterministic in the simulation (always the smallest value, 1).
                9 => a & b,
                10 => a | b,
                11 => a ^ b,
                12 => b < 32 ? a | (1u << (int)b) : a,
                13 => b < 32 ? a & ~(1u << (int)b) : a,
                14 => b < 32 ? a << (int)b : 0,
                15 => b < 32 ? a >> (int)b : 0,
                _ => a,
            };
            Write(command.Destination, result);
        }

        private void SetStream(HdmvCommand command)
        {
            uint op1 = Read(command.Destination);
            uint op2 = Read(command.Source);
            if ((op1 & 0x80000000u) != 0)
            {
                _psr[PsrAudio] = (op1 >> 16) & 0xFFF;
            }

            if ((op1 & 0x8000u) != 0)
            {
                _psr[PsrPg] = (_psr[PsrPg] & ~0xFFFu) | (op1 & 0xFFF);
            }

            // hdmv_vm.c _set_stream copies the display flag unconditionally.
            _psr[PsrPg] = (op1 & 0x4000u) != 0 ? _psr[PsrPg] | 0x80000000u : _psr[PsrPg] & 0x7FFFFFFFu;
            if ((op2 & 0x80000000u) != 0)
            {
                _psr[PsrIgStream] = (op2 >> 16) & 0xFF;
            }

            if ((op2 & 0x8000u) != 0)
            {
                _psr[PsrAngle] = op2 & 0xFF;
            }
        }

        private void Tick()
        {
            if (++_commandBudget > MaxCommandsPerStep)
            {
                throw new InvalidOperationException($"The navigation ran more than {MaxCommandsPerStep} commands without starting playback (an endless loop).");
            }
        }

        // ---- steps ----

        private void EnsureStarted()
        {
            if (_mode == PlayerMode.NotStarted)
            {
                throw new InvalidOperationException("Call Start first.");
            }
        }

        private void Begin()
        {
            _events = [];
            _commandBudget = 0;
            _autoDepth = 0;
            // The activated look lasts one step.
            _activated = null;
        }

        private NavigationStep Finish(string trigger, string? reason)
        {
            string? noOp = _events.Count == 0 ? reason ?? "Nothing happened." : null;
            NavigationStep step = new(trigger, _events, Snapshot(), noOp);
            StepCompleted?.Invoke(this, step);
            return step;
        }

        private void Add(
            NavigationEventKind kind, string description, int? buttonId = null, int? menuIndex = null, int? pageId = null,
            int? titleNumber = null, int? register = null, uint? value = null)
        {
            _events.Add(new NavigationEvent(kind, description, buttonId, menuIndex, pageId, titleNumber, register, value));
        }

        private NavigatorSnapshot Snapshot()
        {
            if (_mode == PlayerMode.Menu && _menuIndex is int m)
            {
                return new NavigatorSnapshot(_mode, m, Plan.Menus[m].Id, _page?.Id, SelectedButton()?.Id, _activated, null);
            }

            if (_mode == PlayerMode.Title && _titleIndex is int t)
            {
                return new NavigatorSnapshot(_mode, null, null, null, null, _activated, Playback(t));
            }

            return new NavigatorSnapshot(_mode, null, null, null, null, null, null);
        }

        private PlaybackState Playback(int titleIndex)
        {
            PlanTitle title = Plan.Titles[titleIndex];
            uint audio = _psr[PsrAudio];
            uint pg = _psr[PsrPg] & 0xFFF;
            bool display = (_psr[PsrPg] & 0x80000000u) != 0;
            int? selected = Plan.InFilmMenu is not null && _page is not null ? SelectedButton()?.Id : null;
            return new PlaybackState(
                titleIndex + 1,
                title.Id,
                title.Label,
                _startChapter,
                audio >= 1 && audio <= title.AudioStreams ? (int)audio : null,
                display && pg >= 1 && pg <= title.SubtitleStreams ? (int)pg : null,
                selected,
                selected is int id && Plan.InFilmMenu is PlanInFilmMenu inFilm && id == inFilm.MenuButton);
        }

        /// <summary>A button as the graphics controller sees it.</summary>
        private sealed record SimButton(
            int Id,
            string Name,
            int Up,
            int Down,
            int Left,
            int Right,
            bool AutoAction,
            int? Group,
            bool GroupDefault,
            IReadOnlyList<HdmvCommand> Commands,
            PlanButton? Source);

        /// <summary>A button overlap group: one visible (enabled) button at a time.</summary>
        private sealed record SimBog(int DefaultValid, IReadOnlyList<SimButton> Buttons);

        /// <summary>An IG page with its BOGs grouped exactly as <see cref="Graphics.MenuGraphicsBuilder"/> groups them.</summary>
        private sealed class SimPage
        {
            private readonly Dictionary<int, (SimButton Button, int Bog)> _byId = [];

            private SimPage(int id, int defaultButton, IReadOnlyList<SimBog> bogs, IReadOnlyList<SimButton> buttons)
            {
                Id = id;
                DefaultButton = defaultButton;
                Bogs = bogs;
                Buttons = buttons;
                for (int i = 0; i < bogs.Count; i++)
                {
                    foreach (SimButton button in bogs[i].Buttons)
                    {
                        _byId[button.Id] = (button, i);
                    }
                }
            }

            public int Id { get; }

            public int DefaultButton { get; }

            public IReadOnlyList<SimBog> Bogs { get; }

            public IReadOnlyList<SimButton> Buttons { get; }

            public static SimPage FromPlan(PlanPage page, IReadOnlyDictionary<ushort, IReadOnlyList<HdmvCommand>> commands)
            {
                List<SimButton> buttons = page.Buttons.Select(b => new SimButton(
                    b.Id, b.Name, b.Up, b.Down, b.Left, b.Right, b.AutoAction, b.Group, b.GroupDefault,
                    commands.TryGetValue(checked((ushort)b.Id), out IReadOnlyList<HdmvCommand>? list) ? list : [],
                    b)).ToList();
                return Create(page.Id, page.DefaultButton, buttons);
            }

            public static SimPage Create(int id, int defaultButton, IReadOnlyList<SimButton> buttons)
            {
                List<(int? Key, List<SimButton> Members)> grouped = [];
                foreach (SimButton button in buttons)
                {
                    int index = button.Group is int key ? grouped.FindIndex(g => g.Key == key) : -1;
                    if (index < 0)
                    {
                        grouped.Add((button.Group, [button]));
                    }
                    else
                    {
                        grouped[index].Members.Add(button);
                    }
                }

                List<SimBog> bogs = grouped.Select(g => new SimBog((g.Members.FirstOrDefault(b => b.GroupDefault) ?? g.Members[0]).Id, g.Members)).ToList();
                return new SimPage(id, defaultButton, bogs, buttons);
            }

            public bool TryFind(int buttonId, out SimButton? button, out int bog)
            {
                if (_byId.TryGetValue(buttonId, out (SimButton Button, int Bog) entry))
                {
                    button = entry.Button;
                    bog = entry.Bog;
                    return true;
                }

                button = null;
                bog = -1;
                return false;
            }
        }
    }
}
