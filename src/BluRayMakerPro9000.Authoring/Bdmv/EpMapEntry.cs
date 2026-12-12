namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// One random-access point of the EP_map: an I/IDR picture that starts a GOP (bdmv-file-formats.md section 4.5).
    /// </summary>
    /// <param name="Pts">33-bit PTS of the picture in 90 kHz.</param>
    /// <param name="Spn">Source packet number of the packet that starts the picture's PES packet.</param>
    /// <param name="EndPositionCode">I_end_position_offset size class 0..7 (0 = unknown).</param>
    public sealed record EpMapEntry(ulong Pts, uint Spn, int EndPositionCode)
    {
        /// <summary>
        /// The I_end_position_offset class of an I picture of <paramref name="pictureBytes"/> bytes (tsMuxeR
        /// <c>composeEP_map_for_one_stream_PID</c>, non-4K thresholds).
        /// </summary>
        public static int EndPositionCodeFor(long pictureBytes)
        {
            return pictureBytes switch
            {
                <= 0 => 0,
                < 131072 => 1,
                < 262144 => 2,
                < 393216 => 3,
                < 589824 => 4,
                < 917504 => 5,
                < 1310720 => 6,
                _ => 7,
            };
        }
    }
}
