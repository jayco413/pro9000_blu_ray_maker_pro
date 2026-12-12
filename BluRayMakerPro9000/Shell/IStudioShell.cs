namespace BluRayMakerPro9000.Shell
{
    /// <summary>What a document window can ask of the main window.</summary>
    internal interface IStudioShell
    {
        /// <summary>Gets the studio session (settings and database services).</summary>
        StudioSession Session { get; }

        /// <summary>Gets the window catalog, which opens or brings forward each kind of window.</summary>
        StudioWindows Windows { get; }

        /// <summary>Gets or sets the slug of the project the Project toolbar works on.</summary>
        string? CurrentProject { get; set; }

        /// <summary>Gets or sets the disc plan the Disc toolbar works on.</summary>
        string? CurrentPlan { get; set; }

        /// <summary>Gets the recently opened projects and plans.</summary>
        RecentItems Recent { get; }

        /// <summary>Opens a project's explorer after checking it exists, and makes it the current project.</summary>
        Task OpenProjectAsync(string slug, ProjectTab tab = ProjectTab.Overview);

        /// <summary>Makes a plan the current plan and opens its preview.</summary>
        void OpenPlan(string path);

        /// <summary>Goes where a keyword-bar text says.</summary>
        Task GoAsync(string? text);

        /// <summary>Shows a message in the status bar.</summary>
        void SetStatus(string message);

        /// <summary>Asks for a file to open; null when cancelled.</summary>
        Task<string?> PickOpenFileAsync(string title, string filterName, params string[] patterns);

        /// <summary>Asks for a file to save; null when cancelled.</summary>
        Task<string?> PickSaveFileAsync(string title, string suggestedName, string filterName, params string[] patterns);

        /// <summary>Asks for a folder; null when cancelled.</summary>
        Task<string?> PickFolderAsync(string title);

        /// <summary>Asks a yes/no question.</summary>
        Task<bool> ConfirmAsync(string title, string message);

        /// <summary>Shows a message with an OK button.</summary>
        Task AlertAsync(string title, string message);
    }
}
