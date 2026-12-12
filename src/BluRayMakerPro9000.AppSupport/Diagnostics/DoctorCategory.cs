namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// What a doctor check examines; decides the exit code of a failed run.
    /// </summary>
    public enum DoctorCategory
    {
        /// <summary>Environment selection and configuration.</summary>
        Environment,

        /// <summary>External tools on Windows and in WSL.</summary>
        Tool,

        /// <summary>The credential and the database.</summary>
        Database,

        /// <summary>Read-only roots and writable workspaces.</summary>
        Storage,
    }
}
