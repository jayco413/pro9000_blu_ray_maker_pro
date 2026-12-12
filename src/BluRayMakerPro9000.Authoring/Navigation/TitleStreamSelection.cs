namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// How a title object sets PSR1/PSR2 before PlayPLatMK. Audio stream 1 is the default; when
    /// <paramref name="AudioStreams"/> is above 1, the value of <see cref="NavigationRegisters.AudioChoice"/> picks the stream
    /// (values outside 2..AudioStreams keep stream 1). Subtitles: <see cref="NavigationRegisters.SubtitleChoice"/> 0 turns
    /// display off (PG stream 1 selected), n in 1..SubtitleStreams selects PG stream n with display on; a title without
    /// PG streams always turns display off.
    /// </summary>
    /// <param name="AudioStreams">Number of primary audio streams in the title's STN table.</param>
    /// <param name="SubtitleStreams">Number of PG streams in the title's STN table (0 for none).</param>
    public sealed record TitleStreamSelection(int AudioStreams, int SubtitleStreams);
}
