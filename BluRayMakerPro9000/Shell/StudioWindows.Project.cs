using Avalonia;
using BluRayMakerPro9000.Windows.ProjectWindows;
using JayCo413.AvaloniaMdi;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>The tabs of the project explorer.</summary>
    internal enum ProjectTab
    {
        /// <summary>Project details.</summary>
        Overview,

        /// <summary>Titles and their segments.</summary>
        Titles,

        /// <summary>Chapters of a title.</summary>
        Chapters,

        /// <summary>Media files.</summary>
        Assets,

        /// <summary>Validation results.</summary>
        Validation,
    }

    /// <summary>The project (database) windows.</summary>
    internal sealed partial class StudioWindows
    {
        /// <summary>
        /// The explorer of one project, on a tab. Asking again for an open explorer brings it forward and switches it to
        /// the tab.
        /// </summary>
        public MdiWindow ProjectExplorer(string slug, ProjectTab tab)
        {
            MdiWindow window = Open($"project:{slug}", $"Project: {slug}", "titles", () => new ProjectExplorerView(Shell, slug, tab), new Size(900, 600));
            (window.Content as ProjectExplorerView)?.ShowTab(tab);
            return window;
        }

        /// <summary>The menu designer of one project. Closing it with unsaved changes asks first.</summary>
        public MdiWindow MenuDesigner(string slug)
        {
            string key = $"menus:{slug}";
            bool isNew = !_open.ContainsKey(key);
            MdiWindow window = Open(key, $"Menu Designer: {slug}", "menus", () => new MenuDesignerView(Shell, slug), new Size(1240, 720));
            if (isNew && window.Content is MenuDesignerView designer)
            {
                window.Closing += (_, e) => designer.HandleClosing(window, e);
            }

            return window;
        }
    }
}
