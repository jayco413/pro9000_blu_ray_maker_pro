using Avalonia;
using Avalonia.Controls;

namespace BluRayMakerPro9000.Windows
{
    /// <summary>Stands in for a window that is still being built.</summary>
    internal sealed class PendingView : UserControl
    {
        /// <summary>Initializes a new instance of the <see cref="PendingView"/> class.</summary>
        public PendingView(string what)
        {
            Content = new TextBlock { Text = $"{what}\nThis window is still being built.", Margin = new Thickness(16), TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        }
    }
}
