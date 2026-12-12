using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using BluRayMakerPro9000.Windows.ProjectWindows;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>Finds and drives named controls of the project windows in headless tests.</summary>
    internal static class ProjectTestUi
    {
        /// <summary>Finds a named control among the visual descendants.</summary>
        public static T Find<T>(Control root, string name)
            where T : Control
        {
            ProjectTestShell.Pump();
            return root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name)
                ?? throw new InvalidOperationException($"No {typeof(T).Name} named {name}.");
        }

        /// <summary>Clicks a named button.</summary>
        public static void Click(Control root, string name)
        {
            Find<Button>(root, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ProjectTestShell.Pump();
        }

        /// <summary>Sets a named text box.</summary>
        public static void Type(Control root, string name, string text)
        {
            Find<TextBox>(root, name).Text = text;
            ProjectTestShell.Pump();
        }

        /// <summary>Selects the choice with the given value in a named drop-down.</summary>
        public static void Choose<T>(Control root, string name, T value)
        {
            ComboBox combo = Find<ComboBox>(root, name);
            ProjectForms.Select(combo, value);
            Assert.NotNull(combo.SelectedItem);
            ProjectTestShell.Pump();
        }
    }
}
