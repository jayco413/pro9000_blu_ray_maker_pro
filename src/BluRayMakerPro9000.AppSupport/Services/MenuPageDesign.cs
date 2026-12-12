using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// One menu page with its elements, in stacking order.
    /// </summary>
    /// <param name="Page">The page.</param>
    /// <param name="Elements">The page's elements by z-order, then name.</param>
    public sealed record MenuPageDesign(MenuPage Page, IReadOnlyList<MenuElement> Elements);
}
