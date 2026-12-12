namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A whole project's authoring model at one moment: the project row and every child row (build records excluded).
    /// Used for validation, export and import.
    /// </summary>
    public sealed record ProjectSnapshot
    {
        /// <summary>Gets the project.</summary>
        public required Project Project { get; init; }

        /// <summary>Gets the assets.</summary>
        public IReadOnlyList<Asset> Assets { get; init; } = [];

        /// <summary>Gets the encode profiles.</summary>
        public IReadOnlyList<EncodeProfile> EncodeProfiles { get; init; } = [];

        /// <summary>Gets the titles.</summary>
        public IReadOnlyList<Title> Titles { get; init; } = [];

        /// <summary>Gets the title segments of every title.</summary>
        public IReadOnlyList<TitleSegment> Segments { get; init; } = [];

        /// <summary>Gets the chapters of every title.</summary>
        public IReadOnlyList<Chapter> Chapters { get; init; } = [];

        /// <summary>Gets the audio tracks of every title.</summary>
        public IReadOnlyList<AudioTrack> AudioTracks { get; init; } = [];

        /// <summary>Gets the subtitle tracks of every title.</summary>
        public IReadOnlyList<SubtitleTrack> SubtitleTracks { get; init; } = [];

        /// <summary>Gets the menus.</summary>
        public IReadOnlyList<Menu> Menus { get; init; } = [];

        /// <summary>Gets the pages of every menu.</summary>
        public IReadOnlyList<MenuPage> MenuPages { get; init; } = [];

        /// <summary>Gets the elements of every menu page.</summary>
        public IReadOnlyList<MenuElement> MenuElements { get; init; } = [];
    }
}
