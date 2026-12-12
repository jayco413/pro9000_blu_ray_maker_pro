using System.Globalization;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Rules for menus: pages numbered within range, elements inside the graphics plane, every button with a valid
    /// action, neighbours and default selections that are buttons on the same page.
    /// </summary>
    public static class MenuRules
    {
        /// <summary>Checks every menu of a project.</summary>
        public static IReadOnlyList<ValidationIssue> Check(ProjectSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            List<ValidationIssue> issues = [];
            foreach (Menu menu in snapshot.Menus.OrderBy(menu => menu.MenuName, StringComparer.Ordinal))
            {
                List<MenuPage> pages = [.. snapshot.MenuPages.Where(page => page.MenuId == menu.MenuId).OrderBy(page => page.PageNumber)];
                if (pages.Count == 0)
                {
                    issues.Add(ValidationIssue.Error("menu.no-pages", $"menu '{menu.MenuName}'", "the menu has no pages."));
                }

                foreach (MenuPage page in pages)
                {
                    CheckPage(snapshot, menu, page, issues);
                }
            }

            return issues;
        }

        private static void CheckPage(ProjectSnapshot snapshot, Menu menu, MenuPage page, List<ValidationIssue> issues)
        {
            string pagePath = string.Create(CultureInfo.InvariantCulture, $"menu '{menu.MenuName}' page {page.PageNumber}");
            if (page.PageNumber < 0 || page.PageNumber > DomainLimits.MaximumMenuPageNumber)
            {
                issues.Add(ValidationIssue.Error("menu.page-number", pagePath, $"page numbers run from 0 to {DomainLimits.MaximumMenuPageNumber}."));
            }

            List<MenuElement> elements = [.. snapshot.MenuElements.Where(element => element.MenuPageId == page.MenuPageId)];
            HashSet<Guid> buttons = [.. elements.Where(element => element.ElementKind == MenuElementKind.Button).Select(element => element.MenuElementId)];
            if (buttons.Count > 0 && page.DefaultElementId is null)
            {
                issues.Add(ValidationIssue.Warning("menu.no-default-button", pagePath, "the page has buttons but no default selection."));
            }

            if (page.DefaultElementId is Guid defaultId && !buttons.Contains(defaultId))
            {
                issues.Add(ValidationIssue.Error("menu.default-not-button", pagePath, "the default selection is not a button on this page."));
            }

            foreach (MenuElement element in elements.OrderBy(element => element.ElementName, StringComparer.Ordinal))
            {
                string path = IssuePath.Of(menu, page, element);
                if (element.X < 0 || element.Y < 0 || element.Width <= 0 || element.Height <= 0
                    || element.X + element.Width > DomainLimits.GraphicsPlaneWidth
                    || element.Y + element.Height > DomainLimits.GraphicsPlaneHeight)
                {
                    issues.Add(ValidationIssue.Error("menu.element-outside-plane", path, "the element does not fit the 1920x1080 graphics plane."));
                }

                if (element.ElementKind != MenuElementKind.Button)
                {
                    continue;
                }

                issues.AddRange(ActionRules.Check(element.ActionJson, path, snapshot));
                foreach ((string direction, Guid? target) in new[]
                {
                    ("up", element.UpElementId), ("down", element.DownElementId),
                    ("left", element.LeftElementId), ("right", element.RightElementId),
                })
                {
                    if (target is Guid id && !buttons.Contains(id))
                    {
                        issues.Add(ValidationIssue.Error("menu.neighbor-not-button", path, $"the {direction} neighbour is not a button on this page."));
                    }
                }
            }
        }
    }
}
