using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>A small modal message box with one or two buttons.</summary>
    internal sealed class MessageDialog : Window
    {
        private MessageDialog(string title, string message, string accept, string? cancel)
        {
            Title = title;
            Width = 440;
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;

            StackPanel buttons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
            Button ok = new() { Content = accept, IsDefault = true, MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center };
            ok.Click += (_, _) => Close(true);
            buttons.Children.Add(ok);
            if (cancel is not null)
            {
                Button no = new() { Content = cancel, IsCancel = true, MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center };
                no.Click += (_, _) => Close(false);
                buttons.Children.Add(no);
            }

            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 16,
                Children = { new SelectableTextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, buttons },
            };
        }

        /// <summary>Shows the dialog; true when the first button was chosen.</summary>
        public static async Task<bool> ShowAsync(Window owner, string title, string message, string accept, string? cancel)
        {
            return await new MessageDialog(title, message, accept, cancel).ShowDialog<bool>(owner);
        }
    }
}
