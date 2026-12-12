namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>One index title: a playlist with chapter marks.</summary>
    /// <param name="PlaylistNumber">mpls number of the title playlist.</param>
    /// <param name="ChapterMarkIndexes">0-based PlayListMark index of each chapter (chapter n = element n-1).</param>
    /// <param name="Streams">
    /// Stream selection applied before the playlist starts, from the audio and subtitle choice registers; null leaves the
    /// player's stream state alone.
    /// </param>
    /// <param name="InFilmIdleButton">
    /// The hidden "Idle" button of the title's always-on in-film menu IG (ADR-0004), or null when the title has none.
    /// The title object selects it (SetButtonPage, page 0) before the playlist starts, so playback always begins with
    /// nothing on screen, whatever button the menu left in PSR10.
    /// </param>
    public sealed record TitleDefinition(
        ushort PlaylistNumber,
        IReadOnlyList<int> ChapterMarkIndexes,
        TitleStreamSelection? Streams = null,
        ushort? InFilmIdleButton = null);
}
