using Avalonia;
using Avalonia.Media;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>A button as the preview draws it on the 1920x1080 plane.</summary>
    /// <param name="Id">The button id.</param>
    /// <param name="Name">The plan's name of the button (drawn when its image is missing).</param>
    /// <param name="Area">Where it is on the plane.</param>
    /// <param name="Image">The image of its current state, or null when the image is missing.</param>
    /// <param name="Clickable">Whether a click activates it (labels, indicators and auto-action buttons are not).</param>
    internal sealed record ScreenButton(int Id, string Name, Rect Area, IImage? Image, bool Clickable);
}
