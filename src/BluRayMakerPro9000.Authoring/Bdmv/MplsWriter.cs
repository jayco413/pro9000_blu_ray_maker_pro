using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Writes PLAYLIST/xxxxx.mpls (MPLS) with a main path only (no SubPaths, no multi-angle).
    /// </summary>
    /// <remarks>
    /// Layout: bdmv-file-formats.md section 3 (libbluray <c>bdnav/mpls_parse.c</c>; tsMuxeR
    /// <c>tsPacket.cpp</c> MPLSParser). Field choices follow tsMuxeR's field-proven output: sequential playback,
    /// audio_mix_app_flag 1, stream_type 1 entries, entry_ES_PID 0xFFFF. Blocks are padded to 16 bits.
    /// </remarks>
    public static class MplsWriter
    {
        private const int AppInfoOffset = 40;
        private const int AppInfoLength = 14;

        /// <summary>Serializes <paramref name="playlist"/>.</summary>
        public static byte[] Write(Playlist playlist)
        {
            Validate(playlist);
            BitWriter writer = new();
            writer.WriteAscii("MPLS", 4);
            writer.WriteAscii(BdmvFormat.Version, 4);
            writer.Write(0, 32); // PlayList_start_address, patched
            writer.Write(0, 32); // PlayListMark_start_address, patched
            writer.Write(0, 32); // ExtensionData_start_address
            writer.PadTo(AppInfoOffset);

            writer.Write(AppInfoLength, 32);
            writer.WriteZeros(8);
            writer.Write(1, 8);   // PlayList_playback_type: sequential (libbluray ignores random/shuffle)
            writer.Write(0, 16);  // playback_count (reserved for sequential)
            playlist.UoMask.WriteTo(writer);
            writer.WriteFlag(false); // PlayList_random_access_flag
            writer.WriteFlag(true);  // audio_mix_app_flag (tsMuxeR writes 1)
            writer.WriteFlag(false); // lossless_may_bypass_mixer_flag
            writer.WriteFlag(false); // MVC_base_view_R_flag
            writer.WriteFlag(false); // SDR_conversion_notification_flag
            writer.WriteZeros(11);
            AlignTo16(writer);

            int playlistStart = writer.Length;
            writer.PatchUInt32(8, (uint)playlistStart);
            WritePlayListBlock(writer, playlist);
            AlignTo16(writer);

            int marksStart = writer.Length;
            writer.PatchUInt32(12, (uint)marksStart);
            writer.Write((uint)(2 + (14 * playlist.Marks.Count)), 32);
            writer.Write((uint)playlist.Marks.Count, 16);
            foreach (PlaylistMark mark in playlist.Marks)
            {
                writer.WriteZeros(8);
                writer.Write((uint)mark.Type, 8);
                writer.Write(mark.PlayItemId, 16);
                writer.Write(mark.TimeStamp, 32);
                writer.Write(mark.EntryEsPid, 16);
                writer.Write(mark.Duration, 32);
            }

            return writer.ToArray();
        }

        private static void WritePlayListBlock(BitWriter writer, Playlist playlist)
        {
            int lengthOffset = writer.Length;
            writer.Write(0, 32);
            writer.WriteZeros(16);
            writer.Write((uint)playlist.PlayItems.Count, 16);
            writer.Write(0, 16); // number_of_SubPaths
            foreach (PlayItem item in playlist.PlayItems)
            {
                WritePlayItem(writer, item);
            }

            writer.PatchUInt32(lengthOffset, (uint)(writer.Length - lengthOffset - 4));
        }

        private static void WritePlayItem(BitWriter writer, PlayItem item)
        {
            int lengthOffset = writer.Length;
            writer.Write(0, 16);
            writer.WriteAscii(item.ClipName, 5);
            writer.WriteAscii("M2TS", 4);
            writer.WriteZeros(11);
            writer.WriteFlag(false); // is_multi_angle
            writer.Write((uint)item.Connection, 4);
            writer.Write(0, 8);      // ref_to_STC_id: clips are muxed with one STC
            writer.Write(item.InTime, 32);
            writer.Write(item.OutTime, 32);
            item.UoMask.WriteTo(writer);
            writer.WriteFlag(false); // PlayItem_random_access_flag
            writer.WriteZeros(7);
            writer.Write((uint)item.Still, 8);
            writer.Write(item.Still == StillMode.Timed ? item.StillTime : (ushort)0, 16);
            WriteStn(writer, item.Streams);
            writer.PatchUInt16(lengthOffset, (ushort)(writer.Length - lengthOffset - 2));
        }

        private static void WriteStn(BitWriter writer, StreamNumberTable stn)
        {
            int lengthOffset = writer.Length;
            writer.Write(0, 16);
            writer.WriteZeros(16);
            writer.Write((uint)stn.Video.Count, 8);
            writer.Write((uint)stn.Audio.Count, 8);
            writer.Write((uint)stn.PresentationGraphics.Count, 8);
            writer.Write((uint)stn.InteractiveGraphics.Count, 8);
            writer.Write(0, 8); // secondary audio
            writer.Write(0, 8); // secondary video
            writer.Write(0, 8); // PiP PG
            writer.Write(0, 8); // Dolby Vision
            writer.WriteZeros(32);

            // Order is fixed by the parser: video, audio, PG, IG (LB mpls_parse.c _parse_stn).
            foreach (StreamEntry entry in stn.Video.Concat(stn.Audio).Concat(stn.PresentationGraphics).Concat(stn.InteractiveGraphics))
            {
                writer.Write(9, 8);   // stream_entry length
                writer.Write(1, 8);   // stream_type 1: stream of the main-path clip
                writer.Write(entry.Pid, 16);
                writer.WriteZeros(48);
                StreamAttributesCodec.WriteStnAttributes(writer, entry.Attributes);
            }

            writer.PatchUInt16(lengthOffset, (ushort)(writer.Length - lengthOffset - 2));
        }

        private static void AlignTo16(BitWriter writer)
        {
            writer.AlignToByte();
            if (writer.Length % 2 != 0)
            {
                writer.WriteZeros(8);
            }
        }

        private static void Validate(Playlist playlist)
        {
            ArgumentNullException.ThrowIfNull(playlist);
            if (playlist.PlayItems.Count == 0)
            {
                throw new ArgumentException("A playlist needs at least one PlayItem.", nameof(playlist));
            }

            foreach (PlayItem item in playlist.PlayItems)
            {
                if (item.ClipName.Length != 5 || !item.ClipName.All(char.IsAsciiDigit))
                {
                    throw new ArgumentException($"Clip names are 5 digits, got '{item.ClipName}'.", nameof(playlist));
                }

                if (item.OutTime <= item.InTime)
                {
                    throw new ArgumentException($"PlayItem {item.ClipName} has OUT_time <= IN_time.", nameof(playlist));
                }

                if (item.Streams.Video.Count + item.Streams.Audio.Count + item.Streams.PresentationGraphics.Count
                    + item.Streams.InteractiveGraphics.Count == 0)
                {
                    throw new ArgumentException($"PlayItem {item.ClipName} has an empty STN table.", nameof(playlist));
                }
            }

            foreach (PlaylistMark mark in playlist.Marks)
            {
                if (mark.PlayItemId >= playlist.PlayItems.Count)
                {
                    throw new ArgumentException($"Mark references PlayItem {mark.PlayItemId}, which does not exist.", nameof(playlist));
                }

                PlayItem item = playlist.PlayItems[mark.PlayItemId];
                if (mark.TimeStamp < item.InTime || mark.TimeStamp > item.OutTime)
                {
                    throw new ArgumentException($"Mark at {mark.TimeStamp} lies outside its PlayItem.", nameof(playlist));
                }
            }
        }
    }
}
