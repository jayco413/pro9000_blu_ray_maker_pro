namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>frame_rate codes (libbluray <c>bdparse.h</c>; bdmv-file-formats.md section 3.5).</summary>
    public enum FrameRate
    {
        /// <summary>Not specified.</summary>
        Unspecified = 0,

        /// <summary>24000/1001.</summary>
        Rate23976 = 1,

        /// <summary>24.</summary>
        Rate24 = 2,

        /// <summary>25.</summary>
        Rate25 = 3,

        /// <summary>30000/1001 (also used for 1080i59.94 / 480i59.94).</summary>
        Rate2997 = 4,

        /// <summary>50.</summary>
        Rate50 = 6,

        /// <summary>60000/1001.</summary>
        Rate5994 = 7,
    }
}
