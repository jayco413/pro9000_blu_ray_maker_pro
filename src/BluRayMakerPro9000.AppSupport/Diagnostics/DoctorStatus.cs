namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// Outcome of one doctor check.
    /// </summary>
    public enum DoctorStatus
    {
        /// <summary>The check passed.</summary>
        Ok,

        /// <summary>Usable, but something deserves attention (an optional tool, an offline archive drive).</summary>
        Warning,

        /// <summary>Something required is missing or broken.</summary>
        Failed,
    }
}
