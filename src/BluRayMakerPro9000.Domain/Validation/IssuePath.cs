using System.Globalization;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Builds the human-readable locations used in <see cref="ValidationIssue.Path"/>.
    /// </summary>
    public static class IssuePath
    {
        /// <summary>Locates a title.</summary>
        public static string Of(Title title)
        {
            ArgumentNullException.ThrowIfNull(title);
            return $"title '{title.DisplayName}'";
        }

        /// <summary>Locates a chapter of a title.</summary>
        public static string Of(Title title, Chapter chapter)
        {
            ArgumentNullException.ThrowIfNull(chapter);
            return string.Create(CultureInfo.InvariantCulture, $"{Of(title)} chapter {chapter.ChapterNumber}");
        }

        /// <summary>Locates an element of a menu page.</summary>
        public static string Of(Menu menu, MenuPage page, MenuElement element)
        {
            ArgumentNullException.ThrowIfNull(menu);
            ArgumentNullException.ThrowIfNull(page);
            ArgumentNullException.ThrowIfNull(element);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"menu '{menu.MenuName}' page {page.PageNumber} element '{element.ElementName}'");
        }
    }
}
