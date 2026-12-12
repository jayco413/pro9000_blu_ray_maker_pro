using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Navigation;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Checks that a navigation action parses and that everything it names exists in the project (no dead ends).
    /// </summary>
    public static class ActionRules
    {
        /// <summary>Checks one action.</summary>
        /// <param name="actionJson">The action JSON.</param>
        /// <param name="path">Where the action is, for messages.</param>
        /// <param name="snapshot">The project the action belongs to.</param>
        public static IReadOnlyList<ValidationIssue> Check(string? actionJson, string path, ProjectSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            if (!NavigationActionParser.TryParse(actionJson, out NavigationAction? action, out string? error))
            {
                return [ValidationIssue.Error("action.invalid", path, $"invalid action: {error}.")];
            }

            List<ValidationIssue> issues = [];
            if (action!.TitleId is Guid titleId)
            {
                if (snapshot.Titles.All(title => title.TitleId != titleId))
                {
                    issues.Add(ValidationIssue.Error("action.unknown-title", path, $"the action names title {titleId}, which is not in the project."));
                }
                else if (action.ChapterNumber is int chapterNumber
                    && !snapshot.Chapters.Any(chapter => chapter.TitleId == titleId && chapter.ChapterNumber == chapterNumber))
                {
                    issues.Add(ValidationIssue.Error("action.unknown-chapter", path, $"the action names chapter {chapterNumber}, which the title does not have."));
                }
            }

            if (action.MenuId is Guid menuId)
            {
                if (snapshot.Menus.All(menu => menu.MenuId != menuId))
                {
                    issues.Add(ValidationIssue.Error("action.unknown-menu", path, $"the action names menu {menuId}, which is not in the project."));
                }
                else if (action.PageNumber is int pageNumber
                    && !snapshot.MenuPages.Any(page => page.MenuId == menuId && page.PageNumber == pageNumber))
                {
                    issues.Add(ValidationIssue.Error("action.unknown-page", path, $"the action names page {pageNumber}, which the menu does not have."));
                }
            }

            if (action.StreamNumber is int stream && stream < 1)
            {
                issues.Add(ValidationIssue.Error("action.invalid-stream", path, "stream numbers start at 1."));
            }

            return issues;
        }
    }
}
