namespace BluRayMakerPro9000.Domain.Navigation
{
    /// <summary>
    /// A parsed navigation action. Which members are set depends on <see cref="Kind"/>.
    /// </summary>
    public sealed record NavigationAction
    {
        /// <summary>Gets the action kind.</summary>
        public required NavigationActionKind Kind { get; init; }

        /// <summary>Gets the target title (play_title, play_chapter, play_next).</summary>
        public Guid? TitleId { get; init; }

        /// <summary>Gets the target chapter number (play_chapter).</summary>
        public int? ChapterNumber { get; init; }

        /// <summary>Gets the target menu (go_page).</summary>
        public Guid? MenuId { get; init; }

        /// <summary>Gets the target page number (go_page).</summary>
        public int? PageNumber { get; init; }

        /// <summary>Gets the stream number, from 1 (set_audio, set_subtitle).</summary>
        public int? StreamNumber { get; init; }

        /// <summary>Gets whether set_subtitle turns subtitles off.</summary>
        public bool IsSubtitleOff { get; init; }
    }
}
