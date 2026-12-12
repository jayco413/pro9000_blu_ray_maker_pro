namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>
    /// Scratch files for the UI tests (never under a media root): stand-in "media" files the asset tests register by
    /// path, and screenshots. They go to <c>BDMAKER_TEST_OUTPUT</c> when set, else to the system temp folder.
    /// </summary>
    internal static class ProjectTestFiles
    {
        /// <summary>The variable that redirects the scratch output (for example to keep screenshots).</summary>
        public const string OutputVariable = "BDMAKER_TEST_OUTPUT";

        /// <summary>The scratch output root.</summary>
        public static readonly string OutputRoot = string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(OutputVariable))
            ? Path.Combine(Path.GetTempPath(), "BluRayMakerPro9000")
            : Environment.GetEnvironmentVariable(OutputVariable)!.Trim();

        /// <summary>The scratch folder.</summary>
        public static readonly string Folder = Path.Combine(OutputRoot, "ui-tests");

        /// <summary>Where the menu designer screenshot is saved.</summary>
        public static readonly string ScreenshotPath = Path.Combine(OutputRoot, "menu-designer.png");

        /// <summary>Creates (or reuses) a small scratch file with the given name and returns its path.</summary>
        public static string Create(string name, byte[]? content = null)
        {
            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, name);
            File.WriteAllBytes(path, content ?? [0x00, 0x01, 0x02, 0x03]);
            return path;
        }
    }
}
