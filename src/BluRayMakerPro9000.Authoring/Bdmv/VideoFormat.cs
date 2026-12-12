namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>video_format codes (libbluray <c>bdparse.h</c>; bdmv-file-formats.md section 3.5).</summary>
    public enum VideoFormat
    {
        /// <summary>Not specified (tsMuxeR writes 0 in index.bdmv).</summary>
        Unspecified = 0,

        /// <summary>720x480 interlaced.</summary>
        Format480i = 1,

        /// <summary>720x576 interlaced.</summary>
        Format576i = 2,

        /// <summary>720x480 progressive.</summary>
        Format480p = 3,

        /// <summary>1920x1080 interlaced.</summary>
        Format1080i = 4,

        /// <summary>1280x720 progressive.</summary>
        Format720p = 5,

        /// <summary>1920x1080 progressive.</summary>
        Format1080p = 6,

        /// <summary>720x576 progressive.</summary>
        Format576p = 7,
    }
}
