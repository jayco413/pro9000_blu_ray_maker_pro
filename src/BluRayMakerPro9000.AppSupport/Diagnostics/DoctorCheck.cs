namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// One doctor finding.
    /// </summary>
    /// <param name="Name">What was checked, for example <c>tool ffmpeg</c>.</param>
    /// <param name="Category">The kind of check.</param>
    /// <param name="Status">The outcome.</param>
    /// <param name="Detail">The location, version or problem (never a secret).</param>
    public sealed record DoctorCheck(string Name, DoctorCategory Category, DoctorStatus Status, string Detail);
}
