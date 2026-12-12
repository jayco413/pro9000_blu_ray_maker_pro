using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows
{
    /// <summary>Small builders shared by the document windows, so they look alike.</summary>
    internal static class ViewParts
    {
        /// <summary>A strip of icon buttons along the bottom of a window.</summary>
        public static Border ButtonStrip(params Control[] buttons)
        {
            StackPanel panel = new() { Orientation = Orientation.Horizontal };
            foreach (Control button in buttons)
            {
                panel.Children.Add(button);
            }

            Border strip = new() { Child = panel };
            strip.Classes.Add("buttonstrip");
            return strip;
        }

        /// <summary>A button with a small toolbar icon and a label.</summary>
        public static Button IconButton(string name, string icon, string label, EventHandler<Avalonia.Interactivity.RoutedEventArgs> click, string? tip = null)
        {
            Button button = new()
            {
                Name = name,
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Children =
                    {
                        new Image { Source = StudioWindows.Icon(icon), Width = 20, Height = 20 },
                        new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center },
                    },
                },
            };
            AutomationProperties.SetName(button, label);
            if (tip is not null)
            {
                ToolTip.SetTip(button, tip);
            }

            button.Click += click;
            return button;
        }

        /// <summary>A heading.</summary>
        public static TextBlock Heading(string text)
        {
            TextBlock block = new() { Text = text };
            block.Classes.Add("heading");
            return block;
        }

        /// <summary>A grey explanatory line.</summary>
        public static TextBlock Hint(string text, string? name = null)
        {
            TextBlock block = new() { Text = text, Name = name };
            block.Classes.Add("hint");
            return block;
        }

        /// <summary>Green for OK.</summary>
        public static readonly IBrush OkBrush = new SolidColorBrush(Color.Parse("#FF1E7B34"));

        /// <summary>Amber for warnings.</summary>
        public static readonly IBrush WarningBrush = new SolidColorBrush(Color.Parse("#FFB36B00"));

        /// <summary>Red for failures and errors.</summary>
        public static readonly IBrush FailedBrush = new SolidColorBrush(Color.Parse("#FFB3261E"));

        /// <summary>A colored status word (OK, Warning, Failed).</summary>
        public static TextBlock StatusWord(string text, IBrush brush)
        {
            return new TextBlock { Text = text, FontWeight = FontWeight.Bold, Width = 70, Foreground = brush };
        }

        /// <summary>The window body: content above a bottom strip.</summary>
        public static DockPanel Body(Control content, Border? strip = null, Thickness? margin = null)
        {
            DockPanel dock = new();
            if (strip is not null)
            {
                DockPanel.SetDock(strip, Dock.Bottom);
                dock.Children.Add(strip);
            }

            if (margin is { } m)
            {
                content.Margin = m;
            }

            dock.Children.Add(content);
            return dock;
        }
    }
}
