namespace BluRayMakerPro9000.Domain.Navigation
{
    /// <summary>
    /// The kinds of navigation action a button or a title end can carry (<c>docs/architecture/database.md</c>, Notes).
    /// </summary>
    public enum NavigationActionKind
    {
        /// <summary><c>play_title {title}</c>: play a title from the start.</summary>
        PlayTitle,

        /// <summary><c>play_chapter {title, chapter}</c>: play a title from a chapter.</summary>
        PlayChapter,

        /// <summary><c>go_page {menu, page}</c>: show a menu page.</summary>
        GoPage,

        /// <summary><c>set_audio {stream}</c>: select an audio stream.</summary>
        SetAudio,

        /// <summary><c>set_subtitle {stream|off}</c>: select a subtitle stream or turn subtitles off.</summary>
        SetSubtitle,

        /// <summary><c>resume</c>: resume interrupted playback.</summary>
        Resume,

        /// <summary><c>return_to_menu</c>: go back to the menu that started playback.</summary>
        ReturnToMenu,

        /// <summary><c>play_next {title}</c>: play the given title next.</summary>
        PlayNext,
    }
}
