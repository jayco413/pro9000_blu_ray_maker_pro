using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Writes BDMV/index.bdmv (INDX) for a 2D HDMV disc.
    /// </summary>
    /// <remarks>
    /// Layout: bdmv-file-formats.md section 1 (libbluray <c>bdnav/index_parse.c</c>, tsMuxeR
    /// <c>blurayHelper.cpp</c>). AppInfoBDMV is fixed at length 34 with SS_content_exist_flag = 0 (a 02xx version
    /// with SS = 1 switches libbluray to the 3D profile), video format / frame rate 0 as tsMuxeR writes, and no
    /// extension data.
    /// </remarks>
    public static class IndexBdmvWriter
    {
        private const int AppInfoOffset = 40;
        private const int AppInfoLength = 34;
        private const int IndexesOffset = AppInfoOffset + 4 + AppInfoLength; // 78 = 0x4E

        /// <summary>Serializes <paramref name="table"/>.</summary>
        public static byte[] Write(IndexTable table)
        {
            ArgumentNullException.ThrowIfNull(table);
            if (table.Titles.Count > 999)
            {
                throw new ArgumentException("A disc holds at most 999 titles.", nameof(table));
            }

            BitWriter writer = new();
            writer.WriteAscii("INDX", 4);
            writer.WriteAscii(BdmvFormat.Version, 4);
            writer.Write(IndexesOffset, 32);
            writer.Write(0, 32); // ExtensionData_start_address
            writer.PadTo(AppInfoOffset);

            writer.Write(AppInfoLength, 32);
            writer.WriteZeros(1);  // reserved
            writer.WriteFlag(false); // initial_output_mode_preference: 2D
            writer.WriteFlag(false); // SS_content_exist_flag
            writer.WriteZeros(1);
            writer.Write(0, 4);    // initial_dynamic_range_type
            writer.Write(0, 4);    // video_format (ignored by libbluray; tsMuxeR writes 0)
            writer.Write(0, 4);    // frame_rate
            writer.WriteZeros(32 * 8); // content_provider_user_data
            writer.PadTo(IndexesOffset);

            writer.Write((uint)(12 + 12 + 2 + (12 * table.Titles.Count)), 32);
            WriteEntry(writer, table.FirstPlay, isTitle: false);
            WriteEntry(writer, table.TopMenu, isTitle: false);
            writer.Write((uint)table.Titles.Count, 16);
            foreach (IndexEntry title in table.Titles)
            {
                if (title.MovieObjectId == BdmvFormat.NoObject)
                {
                    throw new ArgumentException("Every title needs a movie object.", nameof(table));
                }

                WriteEntry(writer, title, isTitle: true);
            }

            return writer.ToArray();
        }

        private static void WriteEntry(BitWriter writer, IndexEntry entry, bool isTitle)
        {
            writer.Write(1, 2); // object_type 1 = HDMV
            writer.Write(isTitle ? (uint)entry.Access : 0, 2);
            writer.WriteZeros(28);
            writer.Write((uint)entry.PlaybackType, 2);
            writer.WriteZeros(14);
            writer.Write(entry.MovieObjectId, 16);
            writer.WriteZeros(32);
        }
    }
}
