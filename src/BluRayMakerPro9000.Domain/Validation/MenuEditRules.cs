using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Rules for one edit of a menu in a designer: the errors an edit would introduce, found by checking the project before
    /// and after the edit and keeping only the errors that are new. A half-built menu (for example a menu with no pages
    /// yet) and problems that were already there never block an unrelated edit.
    /// </summary>
    public static class MenuEditRules
    {
        /// <summary>Returns the errors that <paramref name="after"/> has and <paramref name="before"/> did not.</summary>
        /// <param name="before">The project as stored.</param>
        /// <param name="after">The project as it would be after the edit.</param>
        public static IReadOnlyList<ValidationIssue> NewErrors(ProjectSnapshot before, ProjectSnapshot after)
        {
            ArgumentNullException.ThrowIfNull(before);
            ArgumentNullException.ThrowIfNull(after);
            HashSet<ValidationIssue> existing = [.. Errors(before)];
            return [.. Errors(after).Where(issue => !existing.Contains(issue)).Distinct()];
        }

        /// <summary>
        /// Checks the menus of a project: the <see cref="MenuRules"/> errors (except "menu has no pages") and the structural
        /// rules a designer edit can break: names present and unique, assets that exist, buttons with an action.
        /// </summary>
        public static IReadOnlyList<ValidationIssue> Errors(ProjectSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            List<ValidationIssue> issues =
            [
                .. MenuRules.Check(snapshot).Where(issue => issue.Severity == ValidationSeverity.Error && issue.Code != "menu.no-pages"),
            ];
            HashSet<Guid> assets = [.. snapshot.Assets.Select(asset => asset.AssetId)];
            foreach (IGrouping<string, Menu> group in snapshot.Menus.GroupBy(menu => menu.MenuName, StringComparer.Ordinal))
            {
                if (group.Count() > 1)
                {
                    issues.Add(ValidationIssue.Error("menu.duplicate-name", $"menu '{group.Key}'", "another menu of the project has this name."));
                }
            }

            foreach (Menu menu in snapshot.Menus)
            {
                string menuPath = $"menu '{menu.MenuName}'";
                RequireText(menu.MenuName, "menu.name-empty", "menu", issues);
                RequireAsset(menu.BackgroundAssetId, assets, "menu.unknown-asset", menuPath, "background", issues);
                RequireAsset(menu.MusicAssetId, assets, "menu.unknown-asset", menuPath, "music", issues);
                CheckPages(snapshot, menu, assets, issues);
            }

            return issues;
        }

        private static void CheckPages(ProjectSnapshot snapshot, Menu menu, HashSet<Guid> assets, List<ValidationIssue> issues)
        {
            List<MenuPage> pages = [.. snapshot.MenuPages.Where(page => page.MenuId == menu.MenuId)];
            foreach (IGrouping<int, MenuPage> group in pages.GroupBy(page => page.PageNumber))
            {
                if (group.Count() > 1)
                {
                    issues.Add(ValidationIssue.Error("menu.duplicate-page-number", $"menu '{menu.MenuName}' page {group.Key}", "another page of the menu has this number."));
                }
            }

            foreach (MenuPage page in pages)
            {
                string pagePath = $"menu '{menu.MenuName}' page {page.PageNumber}";
                RequireAsset(page.BackgroundAssetId, assets, "menu.unknown-asset", pagePath, "background", issues);
                List<MenuElement> elements = [.. snapshot.MenuElements.Where(element => element.MenuPageId == page.MenuPageId)];
                foreach (IGrouping<string, MenuElement> group in elements.GroupBy(element => element.ElementName, StringComparer.Ordinal))
                {
                    if (group.Count() > 1)
                    {
                        issues.Add(ValidationIssue.Error("menu.duplicate-element-name", $"{pagePath} element '{group.Key}'", "another element of the page has this name."));
                    }
                }

                foreach (MenuElement element in elements)
                {
                    string path = IssuePath.Of(menu, page, element);
                    RequireText(element.ElementName, "menu.element-name-empty", pagePath + " element", issues);
                    RequireAsset(element.NormalAssetId, assets, "menu.unknown-asset", path, "normal art", issues);
                    RequireAsset(element.SelectedAssetId, assets, "menu.unknown-asset", path, "selected art", issues);
                    RequireAsset(element.ActivatedAssetId, assets, "menu.unknown-asset", path, "activated art", issues);
                    if (element.ElementKind == MenuElementKind.Button && string.IsNullOrWhiteSpace(element.ActionJson))
                    {
                        issues.Add(ValidationIssue.Error("menu.button-no-action", path, "a button needs an action."));
                    }
                }
            }
        }

        private static void RequireText(string value, string code, string path, List<ValidationIssue> issues)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                issues.Add(ValidationIssue.Error(code, path, "the name must not be empty."));
            }
        }

        private static void RequireAsset(Guid? assetId, HashSet<Guid> assets, string code, string path, string role, List<ValidationIssue> issues)
        {
            if (assetId is Guid id && !assets.Contains(id))
            {
                issues.Add(ValidationIssue.Error(code, path, $"the {role} asset {id} is not an asset of this project."));
            }
        }
    }
}
