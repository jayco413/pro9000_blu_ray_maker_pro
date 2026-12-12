using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>The item template of the log lists: one wrapping line of text per item.</summary>
    internal static class WrappingLine
    {
        /// <summary>Gets the template.</summary>
        public static IDataTemplate Template { get; } =
            new FuncDataTemplate<string>((line, _) => new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap });
    }
}
