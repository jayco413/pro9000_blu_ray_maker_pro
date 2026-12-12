using Avalonia;
using Avalonia.Media;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>What the preview screen shows: a menu (background and buttons) or a dark card with a line of text.</summary>
    /// <param name="Background">The menu background, or null (drawn dark).</param>
    /// <param name="Buttons">The drawn buttons, bottom to top.</param>
    /// <param name="Card">The text of the dark card (a title playing, the player stopped), or null for a menu.</param>
    /// <param name="Hint">The in-film menu hint image and where it goes on the plane, or null.</param>
    internal sealed record ScreenFrame(IImage? Background, IReadOnlyList<ScreenButton> Buttons, string? Card, (IImage Image, Rect Area)? Hint)
    {
        /// <summary>An empty, dark screen.</summary>
        public static ScreenFrame Empty { get; } = new(null, [], null, null);
    }
}
