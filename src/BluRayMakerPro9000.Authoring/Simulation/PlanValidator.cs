using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>
    /// Lints an <see cref="AuthoringPlan"/> without compiling it, so a designer sees every problem at once: broken
    /// neighbor links, unreachable buttons, actions that name missing menus, pages, titles, chapters or buttons, buttons
    /// outside the 1920x1080 plane, overlapping buttons and missing or mis-sized image files.
    /// </summary>
    /// <remarks>
    /// Reachability: on each page the start set is the page default button (or, with 0xFFFF, the first button overlap
    /// group's default, the player's "first valid button"), every button another action selects on arrival (showPage /
    /// showMenu targets, syncOptions focus and fallback buttons) and every auto-action button; arrows are followed from
    /// there. Buttons without an action (labels, indicators) and auto-action buttons are never reported as unreachable.
    /// Overlap ignores pairs in the same overlap group (only one of them shows at a time).
    /// </remarks>
    public static class PlanValidator
    {
        private const int NoButton = 0xFFFF;

        /// <summary>Validates <paramref name="plan"/>; checks files on disk when <paramref name="planDirectory"/> is given.</summary>
        /// <param name="plan">The plan.</param>
        /// <param name="planDirectory">Directory the plan's relative paths are relative to, or null to skip file checks.</param>
        public static IReadOnlyList<PlanIssue> Validate(AuthoringPlan plan, string? planDirectory = null)
        {
            return Validate(plan, planDirectory, path => File.Exists(path) ? new FileInfo(path).Length : null);
        }

        /// <summary>Validates <paramref name="plan"/> with an injectable file lookup (tests).</summary>
        /// <param name="plan">The plan.</param>
        /// <param name="planDirectory">Directory the plan's relative paths are relative to, or null to skip file checks.</param>
        /// <param name="fileLength">Returns a file's length in bytes, or null when it does not exist.</param>
        public static IReadOnlyList<PlanIssue> Validate(AuthoringPlan plan, string? planDirectory, Func<string, long?> fileLength)
        {
            ArgumentNullException.ThrowIfNull(plan);
            ArgumentNullException.ThrowIfNull(fileLength);
            List<PlanIssue> issues = [];
            CheckTopLevel(plan, issues);
            CheckTitles(plan, issues);
            for (int m = 0; m < plan.Menus.Count; m++)
            {
                CheckMenu(plan, m, issues);
            }

            CheckInFilmMenu(plan, issues);
            if (planDirectory is not null)
            {
                CheckFiles(plan, planDirectory, fileLength, issues);
            }

            return issues;
        }

        private static void CheckTopLevel(AuthoringPlan plan, List<PlanIssue> issues)
        {
            if (plan.TopMenu < 0 || plan.TopMenu >= plan.Menus.Count)
            {
                issues.Add(Error(PlanIssueCode.InvalidTopMenu, $"The top menu index {plan.TopMenu} names no menu (the plan has {plan.Menus.Count})."));
            }

            Dictionary<int, string> seen = [];
            for (int m = 0; m < plan.Menus.Count; m++)
            {
                PlanMenu menu = plan.Menus[m];
                foreach (PlanPage page in menu.Pages)
                {
                    foreach (PlanButton button in page.Buttons)
                    {
                        string where = $"menu {menu.Id} page {page.Id}";
                        if (!seen.TryAdd(button.Id, where))
                        {
                            issues.Add(Error(PlanIssueCode.DuplicateButtonId, $"Button id {button.Id} ({button.Name}) on {where} is also used on {seen[button.Id]}; ids must be unique per disc.",
                                m, menu.Id, page.Id, button.Id));
                        }
                    }
                }
            }
        }

        private static void CheckTitles(AuthoringPlan plan, List<PlanIssue> issues)
        {
            for (int t = 0; t < plan.Titles.Count; t++)
            {
                PlanTitle title = plan.Titles[t];
                if (title.AudioStreams is < 1 or > 32 || title.SubtitleStreams is < 0 or > 255)
                {
                    issues.Add(Error(PlanIssueCode.InvalidTitle, $"Title {t + 1} ({title.Id}) needs 1-32 audio streams and 0-255 subtitle streams (has {title.AudioStreams} and {title.SubtitleStreams})."));
                }

                if (title.Chapters.Count == 0)
                {
                    issues.Add(Error(PlanIssueCode.InvalidTitle, $"Title {t + 1} ({title.Id}) has no chapters (chapter 1 at 0 s is required)."));
                    continue;
                }

                for (int i = 0; i < title.Chapters.Count; i++)
                {
                    PlanChapter chapter = title.Chapters[i];
                    if (chapter.N != i + 1 || chapter.TimeS < 0 || (i == 0 && chapter.TimeS != 0) || (i > 0 && chapter.TimeS <= title.Chapters[i - 1].TimeS))
                    {
                        issues.Add(Error(PlanIssueCode.InvalidTitle,
                            $"Title {t + 1} ({title.Id}): chapters must be numbered 1..n, start at 0 s and increase (chapter {chapter.N} at {chapter.TimeS} s)."));
                        break;
                    }
                }
            }
        }

        private static void CheckMenu(AuthoringPlan plan, int menuIndex, List<PlanIssue> issues)
        {
            PlanMenu menu = plan.Menus[menuIndex];
            if (menu.Pages.All(p => p.Id != 0))
            {
                issues.Add(Error(PlanIssueCode.InvalidPages, $"Menu {menu.Id} has no page 0.", menuIndex, menu.Id));
            }

            foreach (IGrouping<int, PlanPage> duplicate in menu.Pages.GroupBy(p => p.Id).Where(g => g.Count() > 1))
            {
                issues.Add(Error(PlanIssueCode.InvalidPages, $"Menu {menu.Id} uses page id {duplicate.Key} {duplicate.Count()} times.", menuIndex, menu.Id, duplicate.Key));
            }

            List<PlanButton> restores = menu.Pages.SelectMany(p => p.Buttons).Where(b => b.Action.Type == "restorePage").ToList();
            if (restores.Count > 1)
            {
                issues.Add(Error(PlanIssueCode.InvalidRestorePage, $"Menu {menu.Id} has {restores.Count} restorePage buttons; at most one is allowed.", menuIndex, menu.Id));
            }

            foreach (PlanPage page in menu.Pages)
            {
                Dictionary<int, PlanButton> onPage = [];
                foreach (PlanButton button in page.Buttons)
                {
                    onPage.TryAdd(button.Id, button);
                }

                if (page.DefaultButton != NoButton && !onPage.ContainsKey(page.DefaultButton))
                {
                    issues.Add(Error(PlanIssueCode.InvalidDefaultButton, $"Menu {menu.Id} page {page.Id}: default button {page.DefaultButton} is not on the page.", menuIndex, menu.Id, page.Id));
                }

                foreach (PlanButton button in page.Buttons)
                {
                    CheckButton(plan, menuIndex, page, button, onPage, restores.Count > 0, issues);
                }

                CheckReachability(plan, menuIndex, page, onPage, issues);
                CheckOverlaps(menuIndex, menu, page, issues);
            }
        }

        private static void CheckButton(
            AuthoringPlan plan, int menuIndex, PlanPage page, PlanButton button, Dictionary<int, PlanButton> onPage, bool menuRestores, List<PlanIssue> issues)
        {
            PlanMenu menu = plan.Menus[menuIndex];
            string where = $"Menu {menu.Id} page {page.Id} button {button.Id} ({button.Name})";
            PlanIssue Issue(PlanIssueSeverity severity, PlanIssueCode code, string message) =>
                new(severity, code, $"{where}: {message}", menuIndex, menu.Id, page.Id, button.Id);

            foreach ((string direction, int neighbor) in new[] { ("up", button.Up), ("down", button.Down), ("left", button.Left), ("right", button.Right) })
            {
                if (!onPage.ContainsKey(neighbor))
                {
                    issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingNeighbor, $"{direction} neighbor {neighbor} is not on the page."));
                }
            }

            if (button.Width <= 0 || button.Height <= 0 || button.X < 0 || button.Y < 0
                || (long)button.X + button.Width > DomainLimits.GraphicsPlaneWidth
                || (long)button.Y + button.Height > DomainLimits.GraphicsPlaneHeight)
            {
                issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.OutOfFrame,
                    $"{button.Width}x{button.Height} at ({button.X},{button.Y}) does not fit the {DomainLimits.GraphicsPlaneWidth}x{DomainLimits.GraphicsPlaneHeight} plane."));
            }

            PlanAction action = button.Action;
            bool Need(object? value, string field)
            {
                if (value is null)
                {
                    issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingActionField, $"{action.Type} lacks '{field}'."));
                    return false;
                }

                return true;
            }

            void RequireOnPage(int id, string role)
            {
                if (!onPage.ContainsKey(id))
                {
                    issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingButton, $"{action.Type} refers to {role} button {id}, which is not on its page {page.Id}."));
                }
            }

            void RequireRegister(int register)
            {
                if (register is < 5 or > 4095)
                {
                    issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.InvalidRegister, $"stores a choice in r{register}; r0-r4 belong to the navigation compiler (use r5-r4095)."));
                }
            }

            switch (action.Type)
            {
                case "playTitle":
                    if (Need(action.Title, "title") && (action.Title < 1 || action.Title > plan.Titles.Count))
                    {
                        issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingTitle, $"plays title {action.Title}; the plan has titles 1-{plan.Titles.Count}."));
                    }

                    break;
                case "playChapter":
                    if (Need(action.Title, "title") & Need(action.Chapter, "chapter"))
                    {
                        if (action.Title < 1 || action.Title > plan.Titles.Count)
                        {
                            issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingTitle, $"plays title {action.Title}; the plan has titles 1-{plan.Titles.Count}."));
                        }
                        else if (action.Chapter < 1 || action.Chapter > plan.Titles[action.Title!.Value - 1].Chapters.Count)
                        {
                            issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingChapter,
                                $"plays chapter {action.Chapter} of title {action.Title}, which has {plan.Titles[action.Title!.Value - 1].Chapters.Count} chapters."));
                        }
                    }

                    break;
                case "showPage":
                    if (Need(action.Page, "page"))
                    {
                        PlanPage? target = menu.Pages.FirstOrDefault(p => p.Id == action.Page);
                        if (target is null)
                        {
                            issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingPage, $"shows page {action.Page}, which menu {menu.Id} lacks."));
                        }
                        else if (action.Button is int b && target.Buttons.All(x => x.Id != b))
                        {
                            issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingButton, $"shows page {action.Page} with button {b}, which is not on that page."));
                        }

                        if (target == page)
                        {
                            issues.Add(Issue(PlanIssueSeverity.Warning, PlanIssueCode.MissingPage, $"shows its own page {page.Id}; players ignore SetButtonPage to the current page."));
                        }

                        if (menuRestores && action.Page != 0 && action.Button is null)
                        {
                            issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingActionField, "in a menu with page restore, a page change must name the button to select ('button')."));
                        }
                    }

                    break;
                case "showMenu":
                    if (Need(action.Menu, "menu"))
                    {
                        if (action.Menu < 0 || action.Menu >= plan.Menus.Count)
                        {
                            issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.MissingMenu, $"shows menu {action.Menu}; the plan has menus 0-{plan.Menus.Count - 1}."));
                        }
                        else if (action.Button is int b && plan.Menus[action.Menu!.Value].Pages.Where(p => p.Id == 0).SelectMany(p => p.Buttons).All(x => x.Id != b))
                        {
                            issues.Add(Issue(PlanIssueSeverity.Warning, PlanIssueCode.MissingButton,
                                $"shows menu {plan.Menus[action.Menu!.Value].Id} with button {b}, which is not on its page 0 (the player falls back to the first button)."));
                        }
                    }

                    break;
                case "selectOption":
                    if (Need(action.Register, "register"))
                    {
                        RequireRegister(action.Register!.Value);
                    }

                    Need(action.Value, "value");
                    if (Need(action.On, "on"))
                    {
                        RequireOnPage(action.On!.Value, "'on' indicator");
                    }

                    foreach (int off in action.Off ?? [])
                    {
                        RequireOnPage(off, "'off' indicator");
                    }

                    break;
                case "syncOptions":
                    if (Need(action.Fallback, "fallback"))
                    {
                        RequireOnPage(action.Fallback!.Value, "fallback");
                    }

                    foreach (PlanOption option in action.Options ?? [])
                    {
                        RequireRegister(option.Register);
                        RequireOnPage(option.On, "'on' indicator");
                        if (option.Focus is int focus)
                        {
                            RequireOnPage(focus, "focus");
                        }
                    }

                    break;
                case "restorePage":
                    if (page.Id != 0)
                    {
                        issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.InvalidRestorePage, "restorePage must be on page 0."));
                    }

                    if (!button.AutoAction)
                    {
                        issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.InvalidRestorePage, "restorePage must be an auto-action button."));
                    }

                    break;
                case "none":
                    break;
                default:
                    issues.Add(Issue(PlanIssueSeverity.Error, PlanIssueCode.UnknownAction, $"unknown action type '{action.Type}'."));
                    break;
            }
        }

        private static void CheckReachability(AuthoringPlan plan, int menuIndex, PlanPage page, Dictionary<int, PlanButton> onPage, List<PlanIssue> issues)
        {
            PlanMenu menu = plan.Menus[menuIndex];
            HashSet<int> start = [];
            if (onPage.ContainsKey(page.DefaultButton))
            {
                start.Add(page.DefaultButton);
            }
            else if (page.Buttons.Count > 0)
            {
                PlanButton first = page.Buttons[0];
                PlanButton firstValid = first.Group is int group
                    ? page.Buttons.Where(b => b.Group == group).FirstOrDefault(b => b.GroupDefault) ?? first
                    : first;
                start.Add(firstValid.Id);
            }

            foreach (PlanButton button in page.Buttons.Where(b => b.AutoAction))
            {
                start.Add(button.Id);
                if (button.Action.Type == "syncOptions")
                {
                    if (button.Action.Fallback is int fallback)
                    {
                        start.Add(fallback);
                    }

                    foreach (PlanOption option in button.Action.Options ?? [])
                    {
                        if (option.Focus is int focus)
                        {
                            start.Add(focus);
                        }
                    }
                }
            }

            foreach (PlanButton other in menu.Pages.SelectMany(p => p.Buttons))
            {
                if (other.Action.Type == "showPage" && other.Action.Page == page.Id && other.Action.Button is int target)
                {
                    start.Add(target);
                }
            }

            if (page.Id == 0)
            {
                foreach (PlanButton other in plan.Menus.SelectMany(m => m.Pages).SelectMany(p => p.Buttons))
                {
                    if (other.Action.Type == "showMenu" && other.Action.Menu == menuIndex && other.Action.Button is int target)
                    {
                        start.Add(target);
                    }
                }
            }

            HashSet<int> reached = [];
            Queue<int> queue = new(start.Where(onPage.ContainsKey));
            while (queue.Count > 0)
            {
                int id = queue.Dequeue();
                if (!reached.Add(id))
                {
                    continue;
                }

                PlanButton button = onPage[id];
                foreach (int next in new[] { button.Up, button.Down, button.Left, button.Right })
                {
                    if (onPage.ContainsKey(next) && !reached.Contains(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            foreach (PlanButton button in page.Buttons)
            {
                if (!reached.Contains(button.Id) && button.Action.Type != "none" && !button.AutoAction)
                {
                    issues.Add(new PlanIssue(PlanIssueSeverity.Warning, PlanIssueCode.UnreachableButton,
                        $"Menu {menu.Id} page {page.Id} button {button.Id} ({button.Name}): no arrow path leads to it from the page's default or arrival buttons.",
                        menuIndex, menu.Id, page.Id, button.Id));
                }
            }
        }

        private static void CheckOverlaps(int menuIndex, PlanMenu menu, PlanPage page, List<PlanIssue> issues)
        {
            IReadOnlyList<PlanButton> buttons = page.Buttons;
            for (int i = 0; i < buttons.Count; i++)
            {
                for (int j = i + 1; j < buttons.Count; j++)
                {
                    PlanButton a = buttons[i];
                    PlanButton b = buttons[j];
                    if (a.Group is int group && b.Group == group)
                    {
                        continue;
                    }

                    int overlapWidth = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
                    int overlapHeight = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
                    if (overlapWidth > 0 && overlapHeight > 0)
                    {
                        issues.Add(new PlanIssue(PlanIssueSeverity.Warning, PlanIssueCode.Overlap,
                            $"Menu {menu.Id} page {page.Id}: button {a.Id} ({a.Name}) at ({a.X},{a.Y}) {a.Width}x{a.Height} overlaps button {b.Id} ({b.Name}) at ({b.X},{b.Y}) {b.Width}x{b.Height} by {overlapWidth}x{overlapHeight} px.",
                            menuIndex, menu.Id, page.Id, a.Id));
                    }
                }
            }
        }

        private static void CheckInFilmMenu(AuthoringPlan plan, List<PlanIssue> issues)
        {
            if (plan.InFilmMenu is not PlanInFilmMenu inFilm)
            {
                return;
            }

            HashSet<int> menuIds = plan.Menus.SelectMany(m => m.Pages).SelectMany(p => p.Buttons).Select(b => b.Id).ToHashSet();
            if (inFilm.IdleButton == inFilm.MenuButton || menuIds.Contains(inFilm.IdleButton) || menuIds.Contains(inFilm.MenuButton))
            {
                issues.Add(Error(PlanIssueCode.InvalidInFilmMenu,
                    $"inFilmMenu: Idle ({inFilm.IdleButton}) and Menu ({inFilm.MenuButton}) need two distinct button ids that no menu uses."));
            }

            if (inFilm.IntervalS <= 0)
            {
                issues.Add(Error(PlanIssueCode.InvalidInFilmMenu, $"inFilmMenu: the interval must be positive (is {inFilm.IntervalS} s)."));
            }

            foreach (PlanHint hint in inFilm.Hints)
            {
                if (hint.Width < Graphics.InFilmMenuGraphics.IdleSize || hint.Height < Graphics.InFilmMenuGraphics.IdleSize || hint.X < 0 || hint.Y < 0
                    || hint.X + hint.Width > hint.PlaneWidth || hint.Y + hint.Height > hint.PlaneHeight)
                {
                    issues.Add(Error(PlanIssueCode.OutOfFrame,
                        $"inFilmMenu: the {hint.Width}x{hint.Height} hint at ({hint.X},{hint.Y}) does not fit the {hint.PlaneWidth}x{hint.PlaneHeight} {hint.Aspect} plane."));
                }
            }
        }

        private static void CheckFiles(AuthoringPlan plan, string planDirectory, Func<string, long?> fileLength, List<PlanIssue> issues)
        {
            Dictionary<string, bool> checkedImages = new(StringComparer.OrdinalIgnoreCase);
            void CheckImage(string relative, int width, int height, string owner, int? menuIndex, string? menuId, int? pageId, int? buttonId)
            {
                string path = Path.Combine(planDirectory, relative);
                string key = $"{path}|{width}x{height}";
                if (!checkedImages.TryAdd(key, true))
                {
                    return;
                }

                long? length = fileLength(path);
                if (length is null)
                {
                    issues.Add(new PlanIssue(PlanIssueSeverity.Error, PlanIssueCode.MissingImage, $"{owner}: image {relative} does not exist.", menuIndex, menuId, pageId, buttonId));
                }
                else if (width > 0 && height > 0 && length != (long)width * height * 4)
                {
                    issues.Add(new PlanIssue(PlanIssueSeverity.Error, PlanIssueCode.ImageSizeMismatch,
                        $"{owner}: image {relative} has {length} bytes; {width}x{height} RGBA needs {(long)width * height * 4}.", menuIndex, menuId, pageId, buttonId));
                }
            }

            for (int m = 0; m < plan.Menus.Count; m++)
            {
                PlanMenu menu = plan.Menus[m];
                foreach ((string kind, string relative) in new[] { ("video", menu.Video), ("audio", menu.Audio) })
                {
                    if (fileLength(Path.Combine(planDirectory, relative)) is null)
                    {
                        issues.Add(new PlanIssue(PlanIssueSeverity.Error, PlanIssueCode.MissingMedia, $"Menu {menu.Id}: {kind} {relative} does not exist.", m, menu.Id));
                    }
                }

                foreach (PlanPage page in menu.Pages)
                {
                    foreach (PlanButton button in page.Buttons)
                    {
                        string owner = $"Menu {menu.Id} page {page.Id} button {button.Id} ({button.Name})";
                        CheckImage(button.Normal, button.Width, button.Height, owner, m, menu.Id, page.Id, button.Id);
                        CheckImage(button.Selected, button.Width, button.Height, owner, m, menu.Id, page.Id, button.Id);
                        CheckImage(button.Activated, button.Width, button.Height, owner, m, menu.Id, page.Id, button.Id);
                    }
                }
            }

            foreach (PlanHint hint in plan.InFilmMenu?.Hints ?? [])
            {
                CheckImage(hint.Image, hint.Width, hint.Height, $"inFilmMenu {hint.PlaneWidth}x{hint.PlaneHeight} {hint.Aspect} hint", null, null, null, null);
            }
        }

        private static PlanIssue Error(PlanIssueCode code, string message, int? menuIndex = null, string? menuId = null, int? pageId = null, int? buttonId = null)
            => new(PlanIssueSeverity.Error, code, message, menuIndex, menuId, pageId, buttonId);
    }
}
