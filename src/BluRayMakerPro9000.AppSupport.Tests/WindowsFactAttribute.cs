namespace BluRayMakerPro9000.AppSupport.Tests
{
    /// <summary>A fact about Windows path rules; skipped on other platforms.</summary>
    public sealed class WindowsFactAttribute : FactAttribute
    {
        public WindowsFactAttribute()
        {
            if (!OperatingSystem.IsWindows())
            {
                Skip = "Windows path rules only.";
            }
        }
    }
}
