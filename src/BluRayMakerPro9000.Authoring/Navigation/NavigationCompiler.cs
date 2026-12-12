using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// Compiles a <see cref="DiscNavigation"/> into movie objects, the index table and IG button commands using
    /// the GPR dispatch pattern (hdmv-navigation.md sections 4-5).
    /// </summary>
    /// <remarks>
    /// <para>Movie object layout: 0 FirstPlay, 1 TopMenu dispatcher, 2.. one object per menu, then one per title.
    /// index.bdmv: FirstPlay -> 0, TopMenu -> 1, Title n -> its title object.</para>
    /// <para>Buttons never play playlists (libbluray rejects PlayPL in button commands): they store state in GPRs
    /// (<see cref="NavigationRegisters"/>) and leave with JumpTitle / JumpObject / SetButtonPage. A title object
    /// plays its playlist from the mark in r0, optionally chains to the next title ("play all"), then sets
    /// r4 = 1 and does JumpTitle 0; the TopMenu object sees r4 and returns to the menu in r2 with the button in r3
    /// preselected. The Top Menu key reaches the same object with r4 = 0 and shows the top menu. Every object ends
    /// in a jump or loop, so none "falls off the end" (libbluray then simply stops).</para>
    /// </remarks>
    public static class NavigationCompiler
    {
        private const int FirstPlayObject = 0;
        private const int TopMenuObject = 1;
        private const int FirstMenuObject = 2;

        /// <summary>Compiles <paramref name="navigation"/>.</summary>
        /// <exception cref="ArgumentException">The navigation is inconsistent (bad references, duplicate button ids).</exception>
        public static CompiledNavigation Compile(DiscNavigation navigation)
        {
            ArgumentNullException.ThrowIfNull(navigation);
            Validate(navigation);
            int menuCount = navigation.Menus.Count;
            int[] menuObjects = Enumerable.Range(FirstMenuObject, menuCount).ToArray();
            int[] titleObjects = Enumerable.Range(FirstMenuObject + menuCount, navigation.Titles.Count).ToArray();

            ushort?[] restoreButtons = navigation.Menus.Select(RestoreButtonOf).ToArray();
            bool tracking = restoreButtons.Any(b => b is not null);
            List<MovieObject> objects =
            [
                CompileFirstPlay(navigation),
                CompileTopMenu(navigation, menuObjects, tracking),
            ];
            for (int m = 0; m < menuCount; m++)
            {
                objects.Add(CompileMenu(m, navigation.Menus[m], restoreButtons[m]));
            }

            for (int t = 0; t < navigation.Titles.Count; t++)
            {
                objects.Add(CompileTitle(t, navigation));
            }

            Dictionary<ushort, IReadOnlyList<HdmvCommand>> buttons = [];
            for (int m = 0; m < menuCount; m++)
            {
                MenuDefinition menu = navigation.Menus[m];
                foreach (MenuPageDefinition page in menu.Pages)
                {
                    uint returnButton = ReturnButtonFor(menu, page);
                    foreach (MenuButtonDefinition button in page.Buttons)
                    {
                        uint remembered = page.PageId == 0 ? button.ButtonId : returnButton;
                        buttons[button.ButtonId] = CompileButton(
                            button, remembered, navigation, menuObjects, tracking, restoreButtons[m] is not null);
                    }
                }
            }

            IndexTable index = new(
                new IndexEntry(FirstPlayObject, HdmvPlaybackType.Interactive),
                new IndexEntry(TopMenuObject, HdmvPlaybackType.Interactive),
                titleObjects.Select(id => new IndexEntry((ushort)id, HdmvPlaybackType.Movie)).ToList());

            return new CompiledNavigation(index, objects, buttons, menuObjects, titleObjects);
        }

        private static MovieObject CompileFirstPlay(DiscNavigation navigation)
        {
            List<HdmvCommand> commands =
            [
                HdmvCommands.Move(NavigationRegisters.StartMark, 0),
                HdmvCommands.Move(NavigationRegisters.PlayAll, 0),
                HdmvCommands.Move(NavigationRegisters.ReturnMenu, (uint)navigation.TopMenuIndex),
                HdmvCommands.Move(NavigationRegisters.ReturnButton, NavigationRegisters.NoButton),
                HdmvCommands.Move(NavigationRegisters.ReturnPending, 0),
                HdmvCommands.Move(NavigationRegisters.AudioChoice, 1),
                HdmvCommands.Move(NavigationRegisters.SubtitleChoice, 0),
                HdmvCommands.Move(NavigationRegisters.ResumePage, 0),
                HdmvCommands.Move(NavigationRegisters.ResumeButton, NavigationRegisters.NoButton),
            ];
            if (navigation.FirstPlayPlaylist is ushort intro)
            {
                commands.Add(HdmvCommands.PlayPlaylist(intro));
            }

            commands.Add(HdmvCommands.JumpTitle(0));

            // FirstPlay: no menu call (the intro cannot be skipped to the menu), no title search (section 4.1).
            return new MovieObject(ResumeIntention: false, MenuCallMask: true, TitleSearchMask: true, commands);
        }

        private static MovieObject CompileTopMenu(DiscNavigation navigation, int[] menuObjects, bool tracking)
        {
            HdmvOperand pending = HdmvOperand.Gpr(NavigationRegisters.ReturnPending);
            HdmvOperand returnMenu = HdmvOperand.Gpr(NavigationRegisters.ReturnMenu);

            // With page tracking, the stored page is cleared first: the Menu key on a sub-page must not bring the
            // sub-page back when the top menu loops.
            List<HdmvCommand> commands = tracking ? [HdmvCommands.Move(NavigationRegisters.ResumePage, 0)] : [];
            uint offset = (uint)commands.Count;
            commands.AddRange(
            [
                HdmvCommands.Move(NavigationRegisters.StartMark, 0),
                HdmvCommands.Move(NavigationRegisters.PlayAll, 0),
                HdmvCommands.Equal(pending, HdmvOperand.Immediate(1)),
                HdmvCommands.Goto(6 + offset),

                // 4-5: the Top Menu key (or FirstPlay): show the top menu.
                HdmvCommands.Move(NavigationRegisters.ReturnMenu, (uint)navigation.TopMenuIndex),
                HdmvCommands.JumpObject((uint)menuObjects[navigation.TopMenuIndex]),

                // 6..: a title ended: go back to the menu it was started from.
                HdmvCommands.Move(NavigationRegisters.ReturnPending, 0),
            ]);
            for (int m = 0; m < menuObjects.Length; m++)
            {
                commands.Add(HdmvCommands.Equal(returnMenu, HdmvOperand.Immediate((uint)m)));
                commands.Add(HdmvCommands.JumpObject((uint)menuObjects[m]));
            }

            commands.Add(HdmvCommands.JumpObject((uint)menuObjects[navigation.TopMenuIndex]));
            return new MovieObject(ResumeIntention: false, MenuCallMask: false, TitleSearchMask: true, commands);
        }

        private static MovieObject CompileMenu(int menuIndex, MenuDefinition menu, ushort? restoreButton)
        {
            if (restoreButton is ushort restore)
            {
                // Each pass of the clip shows page 0 again; when the viewer was on another page (r7 != 0), preselect
                // the hidden auto-action button of page 0, which switches back to page r7 / button r8.
                return new MovieObject(ResumeIntention: false, MenuCallMask: false, TitleSearchMask: true,
                [
                    HdmvCommands.Move(NavigationRegisters.ReturnMenu, (uint)menuIndex),
                    HdmvCommands.SetButtonFromRegister(NavigationRegisters.ReturnButton),
                    HdmvCommands.NotEqual(HdmvOperand.Gpr(NavigationRegisters.ResumePage), HdmvOperand.Immediate(0)),
                    HdmvCommands.SetButtonPage(restore, null),
                    HdmvCommands.PlayPlaylist(menu.PlaylistNumber),
                    HdmvCommands.Goto(2),
                ]);
            }

            // The IG pages use default_selected_button = 0xFFFF, so the player selects PSR10; presetting it from
            // r3 restores the button the user left with. The loop jumps back to the PlayPL only, so the selection
            // the graphics controller keeps in PSR10 survives each pass of a looping menu clip.
            List<HdmvCommand> commands =
            [
                HdmvCommands.Move(NavigationRegisters.ReturnMenu, (uint)menuIndex),
                HdmvCommands.SetButtonFromRegister(NavigationRegisters.ReturnButton),
                HdmvCommands.PlayPlaylist(menu.PlaylistNumber),
                HdmvCommands.Goto(2),
            ];
            return new MovieObject(ResumeIntention: false, MenuCallMask: false, TitleSearchMask: true, commands);
        }

        private static MovieObject CompileTitle(int titleIndex, DiscNavigation navigation)
        {
            TitleDefinition title = navigation.Titles[titleIndex];
            List<HdmvCommand> commands = [.. StreamSelection(title.Streams)];
            if (title.InFilmIdleButton is ushort idle)
            {
                // In a movie object SetButtonPage writes PSR10/PSR11 directly (hdmv_vm.c _set_button_page): the in-film
                // IG pages use default_selected_button 0xFFFF, so playback starts on the hidden Idle button.
                commands.Add(HdmvCommands.SetButtonPage(idle, 0));
            }

            commands.AddRange(
            [
                HdmvCommands.PlayPlaylistAtMark(
                    HdmvOperand.Immediate(title.PlaylistNumber), HdmvOperand.Gpr(NavigationRegisters.StartMark)),
                HdmvCommands.Move(NavigationRegisters.StartMark, 0),
            ]);
            if (titleIndex + 1 < navigation.Titles.Count)
            {
                commands.Add(HdmvCommands.Equal(HdmvOperand.Gpr(NavigationRegisters.PlayAll), HdmvOperand.Immediate(1)));
                commands.Add(HdmvCommands.JumpTitle((uint)(titleIndex + 2)));
            }

            commands.AddRange(ReturnToMenuCommands().Skip(1));

            // Feature titles: resume_intention 1 so a Menu Call can come back with Resume (section 4.1).
            return new MovieObject(ResumeIntention: true, MenuCallMask: false, TitleSearchMask: false, commands);
        }

        /// <summary>
        /// The commands a title object runs after its playlist ends normally (without the "play all" chain): clear the
        /// start mark and play-all flag, flag the return and jump to the TopMenu title, whose object shows the menu the
        /// title was started from with the remembered button. The in-film menu button (ADR-0004) runs exactly these, so
        /// leaving a title with it lands where the title's natural end lands. "Play all" chaining is left out on
        /// purpose: the button means "menu", never "next title".
        /// </summary>
        public static IReadOnlyList<HdmvCommand> ReturnToMenuCommands() =>
        [
            HdmvCommands.Move(NavigationRegisters.StartMark, 0),
            HdmvCommands.Move(NavigationRegisters.PlayAll, 0),
            HdmvCommands.Move(NavigationRegisters.ReturnPending, 1),
            HdmvCommands.JumpTitle(0),
        ];

        /// <summary>
        /// SetStream commands from the choice registers. Each SetStream rewrites the PSR2 display flag (hdmv_vm.c
        /// _set_stream copies op1 bit 14 unconditionally), so the audio commands carry display off and the subtitle
        /// commands come last.
        /// </summary>
        private static List<HdmvCommand> StreamSelection(TitleStreamSelection? streams)
        {
            if (streams is null)
            {
                return [];
            }

            if (streams.AudioStreams < 1 || streams.SubtitleStreams < 0 || streams.AudioStreams > 32 || streams.SubtitleStreams > 255)
            {
                throw new ArgumentException("A title needs 1..32 audio streams and 0..255 subtitle streams.", nameof(streams));
            }

            HdmvOperand audioChoice = HdmvOperand.Gpr(NavigationRegisters.AudioChoice);
            HdmvOperand subtitleChoice = HdmvOperand.Gpr(NavigationRegisters.SubtitleChoice);
            List<HdmvCommand> commands = [HdmvCommands.SetStream(1, null, false, null, null)];
            for (int audio = 2; audio <= streams.AudioStreams; audio++)
            {
                commands.Add(HdmvCommands.Equal(audioChoice, HdmvOperand.Immediate((uint)audio)));
                commands.Add(HdmvCommands.SetStream(audio, null, false, null, null));
            }

            if (streams.SubtitleStreams > 0)
            {
                commands.Add(HdmvCommands.Equal(subtitleChoice, HdmvOperand.Immediate(0)));
                commands.Add(HdmvCommands.SetStream(null, 1, false, null, null));
                for (int pg = 1; pg <= streams.SubtitleStreams; pg++)
                {
                    commands.Add(HdmvCommands.Equal(subtitleChoice, HdmvOperand.Immediate((uint)pg)));
                    commands.Add(HdmvCommands.SetStream(null, pg, true, null, null));
                }
            }

            return commands;
        }

        /// <summary>
        /// The button to preselect when coming back to <paramref name="page"/>'s menu after a title. Players
        /// reopen a menu on page 0 whenever its display set is decoded (libbluray: GC_CTRL_INIT_MENU after every
        /// IG decode, bluray.c), so a button on another page cannot be restored directly; the page-0 button that
        /// leads to that page is remembered instead, or none (the page default) when no such button exists.
        /// </summary>
        private static uint ReturnButtonFor(MenuDefinition menu, MenuPageDefinition page)
        {
            if (page.PageId == 0)
            {
                return NavigationRegisters.NoButton;
            }

            MenuButtonDefinition? opener = menu.Pages.Where(p => p.PageId == 0).SelectMany(p => p.Buttons)
                .FirstOrDefault(b => b.Action is ShowPageAction show && show.PageId == page.PageId);
            return opener?.ButtonId ?? NavigationRegisters.NoButton;
        }

        private static ushort? RestoreButtonOf(MenuDefinition menu)
        {
            return menu.Pages.Where(p => p.PageId == 0).SelectMany(p => p.Buttons)
                .FirstOrDefault(b => b.Action is RestorePageAction)?.ButtonId;
        }

        private static IReadOnlyList<HdmvCommand> CompileButton(
            MenuButtonDefinition button, uint rememberedButton, DiscNavigation navigation, int[] menuObjects, bool tracking, bool trackingMenu)
        {
            List<HdmvCommand> commands = [];
            bool leaves = button.Action is PlayTitleAction or PlayChapterAction or PlayAllAction or ShowMenuAction;
            if (tracking && leaves)
            {
                commands.Add(HdmvCommands.Move(NavigationRegisters.ResumePage, 0));
            }

            if (trackingMenu && button.Action is ShowPageAction show)
            {
                commands.Add(HdmvCommands.Move(NavigationRegisters.ResumePage, show.PageId));
                if (show.PageId != 0)
                {
                    commands.Add(HdmvCommands.Move(NavigationRegisters.ResumeButton, show.ButtonId!.Value));
                }
            }

            commands.AddRange(CompileAction(button, rememberedButton, navigation, menuObjects));
            return commands;
        }

        private static IReadOnlyList<HdmvCommand> CompileAction(
            MenuButtonDefinition button, uint rememberedButton, DiscNavigation navigation, int[] menuObjects)
        {
            HdmvCommand remember = HdmvCommands.Move(NavigationRegisters.ReturnButton, rememberedButton);
            return button.Action switch
            {
                PlayTitleAction play =>
                [
                    remember,
                    HdmvCommands.Move(NavigationRegisters.StartMark, 0),
                    HdmvCommands.Move(NavigationRegisters.PlayAll, 0),
                    HdmvCommands.JumpTitle((uint)play.Title),
                ],
                PlayChapterAction chapter =>
                [
                    remember,
                    HdmvCommands.Move(
                        NavigationRegisters.StartMark,
                        (uint)navigation.Titles[chapter.Title - 1].ChapterMarkIndexes[chapter.Chapter - 1]),
                    HdmvCommands.Move(NavigationRegisters.PlayAll, 0),
                    HdmvCommands.JumpTitle((uint)chapter.Title),
                ],
                PlayAllAction =>
                [
                    remember,
                    HdmvCommands.Move(NavigationRegisters.StartMark, 0),
                    HdmvCommands.Move(NavigationRegisters.PlayAll, 1),
                    HdmvCommands.JumpTitle(1),
                ],
                ShowPageAction page => [HdmvCommands.SetButtonPage(page.ButtonId, page.PageId)],
                ShowMenuAction menu =>
                [
                    HdmvCommands.Move(NavigationRegisters.ReturnButton, menu.ButtonId ?? NavigationRegisters.NoButton),
                    HdmvCommands.JumpObject((uint)menuObjects[menu.MenuIndex]),
                ],
                SelectOptionAction option =>
                [
                    HdmvCommands.Move(option.Register, option.Value),
                    HdmvCommands.EnableButton(option.OnIndicator),
                    .. option.OffIndicators.Select(off => HdmvCommands.EnableButton(off)),
                ],
                SyncOptionsAction sync => CompileSync(sync),
                NoAction => [],
                RestorePageAction => [HdmvCommands.SetButtonPageFromRegisters(NavigationRegisters.ResumeButton, NavigationRegisters.ResumePage)],
                _ => throw new NotSupportedException($"Unsupported menu action {button.Action.GetType().Name}."),
            };
        }

        private static List<HdmvCommand> CompileSync(SyncOptionsAction sync)
        {
            List<HdmvCommand> commands = [];
            foreach (OptionState option in sync.Options)
            {
                commands.Add(HdmvCommands.Equal(HdmvOperand.Gpr(option.Register), HdmvOperand.Immediate(option.Value)));
                commands.Add(HdmvCommands.EnableButton(option.OnIndicator));
            }

            // SetButtonPage terminates the command list, so the first matching focus wins and the fallback runs last.
            foreach (OptionState option in sync.Options.Where(o => o.Focus is not null))
            {
                commands.Add(HdmvCommands.Equal(HdmvOperand.Gpr(option.Register), HdmvOperand.Immediate(option.Value)));
                commands.Add(HdmvCommands.SetButtonPage(option.Focus, null));
            }

            commands.Add(HdmvCommands.SetButtonPage(sync.FallbackFocus, null));
            return commands;
        }

        private static void Validate(DiscNavigation navigation)
        {
            if (navigation.Menus.Count == 0)
            {
                throw new ArgumentException("At least one menu is required.", nameof(navigation));
            }

            if (navigation.TopMenuIndex < 0 || navigation.TopMenuIndex >= navigation.Menus.Count)
            {
                throw new ArgumentException("The top menu index does not name a menu.", nameof(navigation));
            }

            if (navigation.Titles.Count is 0 or > 999)
            {
                throw new ArgumentException("A disc needs 1..999 titles.", nameof(navigation));
            }

            HashSet<ushort> buttonIds = [];
            foreach (MenuDefinition menu in navigation.Menus)
            {
                if (menu.Pages.All(p => p.PageId != 0))
                {
                    throw new ArgumentException($"Menu playlist {menu.PlaylistNumber} has no page 0.", nameof(navigation));
                }

                foreach (MenuButtonDefinition button in menu.Pages.SelectMany(p => p.Buttons))
                {
                    if (!buttonIds.Add(button.ButtonId))
                    {
                        throw new ArgumentException($"Button id {button.ButtonId} is used twice; ids must be unique per disc.", nameof(navigation));
                    }

                    ValidateAction(button, menu, navigation);
                }
            }

            // A menu button with the Idle button's id would be kept in PSR10 by a player that ignores the title's
            // SetButtonPage; distinct ids make the "first valid button" fallback pick Idle as well.
            foreach (TitleDefinition title in navigation.Titles)
            {
                if (title.InFilmIdleButton is ushort idle && buttonIds.Contains(idle))
                {
                    throw new ArgumentException($"Title {title.PlaylistNumber}: in-film Idle button id {idle} is also a menu button id.", nameof(navigation));
                }
            }
        }

        private static void ValidateAction(MenuButtonDefinition button, MenuDefinition menu, DiscNavigation navigation)
        {
            switch (button.Action)
            {
                case PlayTitleAction play when play.Title < 1 || play.Title > navigation.Titles.Count:
                    throw new ArgumentException($"Button {button.ButtonId} plays title {play.Title}, which does not exist.");
                case PlayChapterAction chapter when chapter.Title < 1 || chapter.Title > navigation.Titles.Count
                    || chapter.Chapter < 1 || chapter.Chapter > navigation.Titles[chapter.Title - 1].ChapterMarkIndexes.Count:
                    throw new ArgumentException($"Button {button.ButtonId} plays chapter {chapter.Chapter} of title {chapter.Title}, which does not exist.");
                case ShowPageAction page when menu.Pages.All(p => p.PageId != page.PageId):
                    throw new ArgumentException($"Button {button.ButtonId} shows page {page.PageId}, which its menu lacks.");
                case ShowMenuAction target when target.MenuIndex < 0 || target.MenuIndex >= navigation.Menus.Count:
                    throw new ArgumentException($"Button {button.ButtonId} shows menu {target.MenuIndex}, which does not exist.");
                case RestorePageAction when menu.Pages.First(p => p.Buttons.Contains(button)).PageId != 0
                    || menu.Pages.SelectMany(p => p.Buttons).Count(b => b.Action is RestorePageAction) > 1:
                    throw new ArgumentException($"Button {button.ButtonId}: a menu has at most one page-restore button, on page 0.");
                case ShowPageAction show when show.PageId != 0 && show.ButtonId is null && RestoreButtonOf(menu) is not null:
                    throw new ArgumentException($"Button {button.ButtonId}: in a menu with page restore, a page change names the button to select.");
                case SelectOptionAction option:
                    RequireOnSamePage(button, menu, [option.OnIndicator, .. option.OffIndicators]);
                    RequireChoiceRegister(button, option.Register);
                    break;
                case SyncOptionsAction sync:
                    RequireOnSamePage(button, menu, [
                        sync.FallbackFocus,
                        .. sync.Options.Select(o => o.OnIndicator),
                        .. sync.Options.Where(o => o.Focus is not null).Select(o => o.Focus!.Value)]);
                    foreach (OptionState option in sync.Options)
                    {
                        RequireChoiceRegister(button, option.Register);
                    }

                    break;
            }
        }

        private static void RequireOnSamePage(MenuButtonDefinition button, MenuDefinition menu, IEnumerable<ushort> ids)
        {
            // EnableButton and button-only SetButtonPage act on the current page (graphics_controller.c).
            MenuPageDefinition page = menu.Pages.First(p => p.Buttons.Contains(button));
            foreach (ushort id in ids)
            {
                if (page.Buttons.All(b => b.ButtonId != id))
                {
                    throw new ArgumentException($"Button {button.ButtonId} refers to button {id}, which is not on its page {page.PageId}.");
                }
            }
        }

        private static void RequireChoiceRegister(MenuButtonDefinition button, int register)
        {
            if (register is < 5 or > 4095)
            {
                throw new ArgumentException($"Button {button.ButtonId} stores a choice in r{register}; r0-r4 belong to the navigation compiler.");
            }
        }
    }
}
