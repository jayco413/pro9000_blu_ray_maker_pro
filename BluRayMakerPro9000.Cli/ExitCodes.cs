namespace BluRayMakerPro9000.Cli
{
    /// <summary>
    /// Process exit codes of <c>bdmaker</c> (Project Specific Guidelines/SOLUTION_ARCHITECTURE_GUIDELINES.md section 5).
    /// </summary>
    public static class ExitCodes
    {
        /// <summary>The command succeeded.</summary>
        public const int Success = 0;

        /// <summary>Validation found problems.</summary>
        public const int ValidationFailed = 1;

        /// <summary>The command line was not understood.</summary>
        public const int UsageError = 2;

        /// <summary>A required tool or environment setting is missing.</summary>
        public const int EnvironmentMissing = 3;

        /// <summary>The database could not be reached or refused the operation.</summary>
        public const int DatabaseError = 4;

        /// <summary>A pipeline stage failed.</summary>
        public const int StageFailed = 5;
    }
}
