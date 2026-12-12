namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// External tool locations (configuration section <c>Tools</c>). A value with a folder is a path and may use
    /// <c>%VARIABLE%</c> references; a bare command name (for example <c>ffmpeg</c>) or an empty value is looked up on
    /// PATH. The <c>Wsl*</c> settings name the Linux tools: on Windows they run in the WSL distribution, on Linux natively.
    /// </summary>
    public sealed class ToolOptions
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "Tools";

        /// <summary>Gets or sets the ffmpeg executable (path or command name).</summary>
        public string Ffmpeg { get; set; } = string.Empty;

        /// <summary>Gets or sets the ffprobe executable (path or command name).</summary>
        public string Ffprobe { get; set; } = string.Empty;

        /// <summary>Gets or sets the x264 executable (optional: the Linux x264 is used otherwise).</summary>
        public string X264 { get; set; } = string.Empty;

        /// <summary>Gets or sets the tsMuxeR executable (path or command name).</summary>
        public string TsMuxer { get; set; } = string.Empty;

        /// <summary>Gets or sets the WSL distribution that runs the Linux tools (Windows only).</summary>
        public string WslDistribution { get; set; } = "Ubuntu";

        /// <summary>Gets or sets the Linux folder holding the libbluray developer tools.</summary>
        public string WslLibblurayBin { get; set; } = "/opt/libbluray/bin";

        /// <summary>Gets or sets the Linux commands that must exist (in the WSL distribution on Windows, on PATH on Linux).</summary>
        public List<string> WslCommands { get; set; } = [];

        /// <summary>Gets or sets the libbluray tools that must exist in <see cref="WslLibblurayBin"/>.</summary>
        public List<string> WslLibblurayTools { get; set; } = [];
    }
}
