using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// One menu with its pages and their elements, as the menu designer loads it.
    /// </summary>
    /// <param name="Menu">The menu.</param>
    /// <param name="Pages">The pages by page number, each with its elements.</param>
    public sealed record MenuDesign(Menu Menu, IReadOnlyList<MenuPageDesign> Pages);
}
