namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>The title being played and the streams in effect.</summary>
    /// <param name="TitleNumber">1-based title number.</param>
    /// <param name="TitleId">The plan's title id.</param>
    /// <param name="TitleLabel">The plan's title label.</param>
    /// <param name="StartChapter">1-based chapter playback started at.</param>
    /// <param name="AudioStream">1-based primary audio stream (PSR1), or null when no valid stream is set.</param>
    /// <param name="SubtitleStream">1-based subtitle (PG) stream shown, or null when subtitles are off.</param>
    /// <param name="InFilmSelectedButton">Selected in-film menu button (Idle or Menu), or null without an in-film menu.</param>
    /// <param name="InFilmHintVisible">True while the in-film Menu button is selected, i.e. its "OK: Menu" hint shows.</param>
    public sealed record PlaybackState(
        int TitleNumber,
        string TitleId,
        string TitleLabel,
        int StartChapter,
        int? AudioStream,
        int? SubtitleStream,
        int? InFilmSelectedButton,
        bool InFilmHintVisible);
}
