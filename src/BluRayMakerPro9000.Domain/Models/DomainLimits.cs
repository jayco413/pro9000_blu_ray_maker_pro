namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// Fixed limits of the Blu-ray format and of the studio schema that the domain validates against.
    /// </summary>
    public static class DomainLimits
    {
        /// <summary>Capacity of a single-layer BD-25 in bytes (the schema's default <c>disc_capacity_bytes</c>).</summary>
        public const long Bd25CapacityBytes = 25_025_314_816;

        /// <summary>Width of the 1920x1080 graphics plane in pixels.</summary>
        public const int GraphicsPlaneWidth = 1920;

        /// <summary>Height of the 1920x1080 graphics plane in pixels.</summary>
        public const int GraphicsPlaneHeight = 1080;

        /// <summary>Most entry marks (chapters) one playlist can carry.</summary>
        public const int MaximumChaptersPerTitle = 999;

        /// <summary>Most primary audio streams per playlist item.</summary>
        public const int MaximumAudioTracksPerTitle = 32;

        /// <summary>Most presentation graphics (subtitle) streams per playlist item.</summary>
        public const int MaximumSubtitleTracksPerTitle = 32;

        /// <summary>Largest page number of an interactive-graphics menu.</summary>
        public const int MaximumMenuPageNumber = 254;

        /// <summary>Largest design asset stored inline in the database (16 MiB).</summary>
        public const int MaximumInlineContentBytes = 16 * 1024 * 1024;
    }
}
