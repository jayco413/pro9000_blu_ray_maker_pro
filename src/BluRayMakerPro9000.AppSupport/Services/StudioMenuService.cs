using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;

namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// The menu operations of the GUI's menu designer. Every change is checked against the project's menu rules first
    /// (<see cref="MenuEditRules"/>: elements inside the 1920x1080 plane, buttons with valid actions, default selection and
    /// neighbor links that are buttons on the same page, unique names and numbers, assets of this project); an edit that
    /// would introduce an error is refused with a <see cref="StudioValidationException"/> and nothing is stored. Errors
    /// that were already in the project do not block unrelated edits.
    /// </summary>
    public sealed class StudioMenuService
    {
        private readonly ProjectSnapshotReader _snapshots;
        private readonly MenuRepository _menus;

        /// <summary>Creates the service.</summary>
        public StudioMenuService(ProjectSnapshotReader snapshots, MenuRepository menus)
        {
            _snapshots = snapshots ?? throw new ArgumentNullException(nameof(snapshots));
            _menus = menus ?? throw new ArgumentNullException(nameof(menus));
        }

        /// <summary>Lists a project's menus by name.</summary>
        /// <exception cref="StudioCommandException">There is no such project.</exception>
        public async Task<IReadOnlyList<Menu>> ListMenusAsync(string slug, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            return [.. snapshot.Menus.OrderBy(menu => menu.MenuName, StringComparer.Ordinal)];
        }

        /// <summary>Loads one menu with its pages and elements.</summary>
        /// <param name="slug">The project.</param>
        /// <param name="menuReference">The menu id or (case-insensitive) name.</param>
        /// <param name="cancellationToken">Cancels the load.</param>
        /// <exception cref="StudioCommandException">There is no such project or menu.</exception>
        public async Task<MenuDesign> GetMenuAsync(string slug, string menuReference, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            Menu menu = ResolveMenu(snapshot, menuReference);
            return Design(snapshot, menu);
        }

        /// <summary>Adds a menu to a project (the id, project and row version of <paramref name="menu"/> are ignored).</summary>
        /// <exception cref="StudioValidationException">The menu breaks the menu rules.</exception>
        public async Task<Menu> AddMenuAsync(string slug, Menu menu, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(menu);
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            Menu candidate = menu with { MenuId = Guid.NewGuid(), ProjectId = before.Project.ProjectId };
            Refuse(before, before with { Menus = [.. before.Menus, candidate] });
            return await _menus.AddMenuAsync(candidate with { MenuId = Guid.Empty }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Saves a changed menu (name, kind, assets, loop, settings) if unchanged since <see cref="Menu.RowVersion"/>.</summary>
        /// <exception cref="StudioValidationException">The change breaks the menu rules.</exception>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the menu.</exception>
        public async Task<Menu> UpdateMenuAsync(string slug, Menu menu, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(menu);
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            Menu stored = RequireMenu(before, menu.MenuId);
            Menu candidate = menu with { ProjectId = stored.ProjectId };
            Refuse(before, before with { Menus = [.. before.Menus.Select(m => m.MenuId == stored.MenuId ? candidate : m)] });
            return await _menus.UpdateMenuAsync(candidate, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes a menu with its pages and elements and clears the project's first-play and top-menu references to it.
        /// Refused when a button elsewhere still points at the menu.
        /// </summary>
        /// <exception cref="StudioValidationException">A navigation action still names the menu.</exception>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the menu.</exception>
        public async Task DeleteMenuAsync(string slug, Guid menuId, int rowVersion, CancellationToken cancellationToken)
        {
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            RequireMenu(before, menuId);
            HashSet<Guid> pageIds = [.. before.MenuPages.Where(p => p.MenuId == menuId).Select(p => p.MenuPageId)];
            Refuse(
                before,
                before with
                {
                    Menus = [.. before.Menus.Where(m => m.MenuId != menuId)],
                    MenuPages = [.. before.MenuPages.Where(p => p.MenuId != menuId)],
                    MenuElements = [.. before.MenuElements.Where(e => !pageIds.Contains(e.MenuPageId))],
                });
            await _menus.DeleteMenuAsync(menuId, rowVersion, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Adds a page to a menu (<see cref="MenuPage.MenuId"/> names the menu; the id is ignored).</summary>
        /// <exception cref="StudioValidationException">The page breaks the menu rules.</exception>
        public async Task<MenuPage> AddPageAsync(string slug, MenuPage page, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(page);
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            RequireMenu(before, page.MenuId);
            MenuPage candidate = page with { MenuPageId = Guid.NewGuid(), DefaultElementId = null };
            Refuse(before, before with { MenuPages = [.. before.MenuPages, candidate] });
            return await _menus.AddPageAsync(candidate with { MenuPageId = Guid.Empty }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Saves a changed page (number, name, background, default element, settings). The owning menu cannot change.</summary>
        /// <exception cref="StudioValidationException">The change breaks the menu rules.</exception>
        public async Task<MenuPage> UpdatePageAsync(string slug, MenuPage page, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(page);
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            MenuPage stored = RequirePage(before, page.MenuPageId);
            MenuPage candidate = page with { MenuId = stored.MenuId };
            Refuse(before, before with { MenuPages = [.. before.MenuPages.Select(p => p.MenuPageId == stored.MenuPageId ? candidate : p)] });
            return await _menus.UpdatePageAsync(candidate, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Deletes a page and its elements. Refused when a button elsewhere still points at the page.</summary>
        /// <exception cref="StudioValidationException">A navigation action still names the page.</exception>
        public async Task DeletePageAsync(string slug, Guid menuPageId, CancellationToken cancellationToken)
        {
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            RequirePage(before, menuPageId);
            Refuse(
                before,
                before with
                {
                    MenuPages = [.. before.MenuPages.Where(p => p.MenuPageId != menuPageId)],
                    MenuElements = [.. before.MenuElements.Where(e => e.MenuPageId != menuPageId)],
                });
            await _menus.DeletePageAsync(menuPageId, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Adds an element to a page (<see cref="MenuElement.MenuPageId"/> names the page; the id is ignored).</summary>
        /// <exception cref="StudioValidationException">The element breaks the menu rules.</exception>
        public async Task<MenuElement> AddElementAsync(string slug, MenuElement element, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(element);
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            RequirePage(before, element.MenuPageId);
            MenuElement candidate = element with { MenuElementId = Guid.NewGuid() };
            Refuse(before, before with { MenuElements = [.. before.MenuElements, candidate] });
            return await _menus.AddElementAsync(candidate with { MenuElementId = Guid.Empty }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Saves a changed element (geometry, art, label, neighbors, action). The owning page cannot change.</summary>
        /// <exception cref="StudioValidationException">The change breaks the menu rules.</exception>
        public async Task<MenuElement> UpdateElementAsync(string slug, MenuElement element, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(element);
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            MenuElement stored = RequireElement(before, element.MenuElementId);
            MenuElement candidate = element with { MenuPageId = stored.MenuPageId };
            Refuse(before, before with { MenuElements = [.. before.MenuElements.Select(e => e.MenuElementId == stored.MenuElementId ? candidate : e)] });
            return await _menus.UpdateElementAsync(candidate, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes an element. The page's default selection and the neighbor links of other buttons that pointed at it are
        /// cleared in the same transaction.
        /// </summary>
        public async Task DeleteElementAsync(string slug, Guid menuElementId, CancellationToken cancellationToken)
        {
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            RequireElement(before, menuElementId);
            await _menus.DeleteElementAsync(menuElementId, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Sets (or, with <c>null</c>, clears) the button selected when a page opens.</summary>
        /// <exception cref="StudioValidationException">The element is not a button on the page.</exception>
        public async Task<MenuPage> SetDefaultElementAsync(string slug, Guid menuPageId, Guid? menuElementId, CancellationToken cancellationToken)
        {
            ProjectSnapshot before = await LoadAsync(slug, cancellationToken).ConfigureAwait(false);
            MenuPage stored = RequirePage(before, menuPageId);
            if (menuElementId is Guid elementId && RequireElement(before, elementId).MenuPageId != menuPageId)
            {
                throw new StudioValidationException([ValidationIssue.Error("menu.default-not-button", $"menu page {stored.PageName}", "the default selection is not a button on this page.")]);
            }

            MenuPage candidate = stored with { DefaultElementId = menuElementId };
            Refuse(before, before with { MenuPages = [.. before.MenuPages.Select(p => p.MenuPageId == menuPageId ? candidate : p)] });
            return await _menus.SetDefaultElementAsync(menuPageId, menuElementId, cancellationToken).ConfigureAwait(false);
        }

        private static void Refuse(ProjectSnapshot before, ProjectSnapshot after)
        {
            IReadOnlyList<ValidationIssue> errors = MenuEditRules.NewErrors(before, after);
            if (errors.Count > 0)
            {
                throw new StudioValidationException(errors);
            }
        }

        private static MenuDesign Design(ProjectSnapshot snapshot, Menu menu)
        {
            return new MenuDesign(
                menu,
                [.. snapshot.MenuPages.Where(page => page.MenuId == menu.MenuId).OrderBy(page => page.PageNumber).Select(page => new MenuPageDesign(
                    page,
                    [.. snapshot.MenuElements.Where(element => element.MenuPageId == page.MenuPageId)
                        .OrderBy(element => element.ZOrder).ThenBy(element => element.ElementName, StringComparer.Ordinal)]))]);
        }

        private static Menu ResolveMenu(ProjectSnapshot snapshot, string reference)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reference);
            List<Menu> matches = Guid.TryParse(reference, out Guid id)
                ? [.. snapshot.Menus.Where(menu => menu.MenuId == id)]
                : [.. snapshot.Menus.Where(menu => string.Equals(menu.MenuName, reference, StringComparison.OrdinalIgnoreCase))];
            return matches.Count switch
            {
                1 => matches[0],
                0 => throw new StudioCommandException($"Project '{snapshot.Project.Slug}' has no menu '{reference}'."),
                _ => throw new StudioCommandException($"'{reference}' matches {matches.Count} menus; use the menu id."),
            };
        }

        private static Menu RequireMenu(ProjectSnapshot snapshot, Guid menuId)
        {
            return snapshot.Menus.FirstOrDefault(menu => menu.MenuId == menuId)
                ?? throw new StudioCommandException($"Project '{snapshot.Project.Slug}' has no menu {menuId}.");
        }

        private static MenuPage RequirePage(ProjectSnapshot snapshot, Guid menuPageId)
        {
            return snapshot.MenuPages.FirstOrDefault(page => page.MenuPageId == menuPageId)
                ?? throw new StudioCommandException($"Project '{snapshot.Project.Slug}' has no menu page {menuPageId}.");
        }

        private static MenuElement RequireElement(ProjectSnapshot snapshot, Guid menuElementId)
        {
            return snapshot.MenuElements.FirstOrDefault(element => element.MenuElementId == menuElementId)
                ?? throw new StudioCommandException($"Project '{snapshot.Project.Slug}' has no menu element {menuElementId}.");
        }

        private async Task<ProjectSnapshot> LoadAsync(string slug, CancellationToken cancellationToken)
        {
            return await _snapshots.LoadAsync(slug, cancellationToken).ConfigureAwait(false)
                ?? throw new StudioCommandException($"Project '{slug}' does not exist (bdmaker project list).");
        }
    }
}
