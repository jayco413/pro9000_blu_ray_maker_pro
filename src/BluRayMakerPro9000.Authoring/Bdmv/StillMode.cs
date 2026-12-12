namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>PlayItem still_mode (libbluray <c>bluray.h</c>; bdmv-file-formats.md section 3.4).</summary>
    public enum StillMode
    {
        /// <summary>No still: playback continues at the end of the item.</summary>
        None = 0,

        /// <summary>Hold the last picture for still_time seconds.</summary>
        Timed = 1,

        /// <summary>Hold the last picture until the user acts (still menus).</summary>
        Infinite = 2,
    }
}
