namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// Everything the doctor found.
    /// </summary>
    public sealed record DoctorReport
    {
        /// <summary>Creates the report.</summary>
        public DoctorReport(IEnumerable<DoctorCheck> checks)
        {
            ArgumentNullException.ThrowIfNull(checks);
            Checks = [.. checks];
        }

        /// <summary>Gets the checks in the order run.</summary>
        public IReadOnlyList<DoctorCheck> Checks { get; }

        /// <summary>Gets whether any database check failed.</summary>
        public bool HasDatabaseFailure => Checks.Any(c => c.Status == DoctorStatus.Failed && c.Category == DoctorCategory.Database);

        /// <summary>Gets whether any check other than a database check failed.</summary>
        public bool HasEnvironmentFailure => Checks.Any(c => c.Status == DoctorStatus.Failed && c.Category != DoctorCategory.Database);
    }
}
