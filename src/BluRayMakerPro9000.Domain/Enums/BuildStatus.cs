namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// State of a build (database <c>build.build_status</c>).
    /// </summary>
    public enum BuildStatus
    {
        /// <summary>In progress (<c>running</c>).</summary>
        Running,

        /// <summary>Finished successfully (<c>succeeded</c>).</summary>
        Succeeded,

        /// <summary>Finished with a failure (<c>failed</c>).</summary>
        Failed,

        /// <summary>Stopped before finishing (<c>cancelled</c>).</summary>
        Cancelled,
    }
}
