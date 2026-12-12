using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Writes CLIPINF/xxxxx.clpi in the same block layout tsMuxeR produces (ClipInfo, SequenceInfo, ProgramInfo,
    /// CPI/EP_map, empty ClipMark, empty ExtensionData), each block padded to 32 bits.
    /// </summary>
    /// <remarks>
    /// Layout: bdmv-file-formats.md section 4 (libbluray <c>bdnav/clpi_parse.c</c>; tsMuxeR <c>CLPIParser</c>,
    /// <c>tsPacket.cpp:491-1232</c>).
    /// </remarks>
    public static class ClipInfoWriter
    {
        private const int ClipInfoOffset = 40;
        private const int ClipInfoLength = 176;

        /// <summary>Serializes <paramref name="clip"/>.</summary>
        public static byte[] Write(ClipInfo clip)
        {
            ArgumentNullException.ThrowIfNull(clip);
            BitWriter writer = new();
            writer.WriteAscii("HDMV", 4);
            writer.WriteAscii(BdmvFormat.Version, 4);
            for (int i = 0; i < 5; i++)
            {
                writer.Write(0, 32); // Sequence, Program, CPI, ClipMark, ExtensionData addresses (patched)
            }

            writer.PadTo(ClipInfoOffset);
            WriteClipInfoBlock(writer, clip);
            AlignTo32(writer);

            writer.PatchUInt32(8, (uint)writer.Length);
            WriteSequenceInfo(writer, clip);
            AlignTo32(writer);

            writer.PatchUInt32(12, (uint)writer.Length);
            WriteProgramInfo(writer, clip);
            AlignTo32(writer);

            writer.PatchUInt32(16, (uint)writer.Length);
            WriteCpi(writer, clip);
            AlignTo32(writer);

            writer.PatchUInt32(20, (uint)writer.Length);
            writer.Write(0, 32); // ClipMark: empty (libbluray never parses it)

            writer.PatchUInt32(24, (uint)writer.Length);
            writer.Write(0, 32); // ExtensionData: empty block, as tsMuxeR writes
            return writer.ToArray();
        }

        private static void WriteClipInfoBlock(BitWriter writer, ClipInfo clip)
        {
            writer.Write(ClipInfoLength, 32);
            writer.WriteZeros(16);
            writer.Write(1, 8); // Clip_stream_type: AV stream
            writer.Write((uint)clip.ApplicationType, 8);
            writer.WriteZeros(31);
            writer.WriteFlag(false); // is_ATC_delta
            writer.Write(clip.TsRecordingRate, 32);
            writer.Write(clip.SourcePacketCount, 32);
            writer.WriteZeros(128 * 8);

            // TS_type_info_block: length 30, validity 0x80, "HDMV", 9 + 16 zero bytes (tsMuxeR values).
            writer.Write(30, 16);
            writer.Write(0x80, 8);
            writer.WriteAscii("HDMV", 4);
            writer.WriteZeros(25 * 8);
        }

        private static void WriteSequenceInfo(BitWriter writer, ClipInfo clip)
        {
            writer.Write(22, 32);
            writer.WriteZeros(8);
            writer.Write(1, 8);  // number_of_ATC_sequences
            writer.Write(0, 32); // SPN_ATC_start
            writer.Write(1, 8);  // number_of_STC_sequences
            writer.Write(0, 8);  // offset_STC_id
            writer.Write(clip.PcrPid, 16);
            writer.Write(0, 32); // SPN_STC_start
            writer.Write(clip.PresentationStart, 32);
            writer.Write(clip.PresentationEnd, 32);
        }

        private static void WriteProgramInfo(BitWriter writer, ClipInfo clip)
        {
            writer.Write((uint)(10 + (24 * clip.Streams.Count)), 32);
            writer.WriteZeros(8);
            writer.Write(1, 8);  // number_of_program_sequences
            writer.Write(0, 32); // SPN_program_sequence_start
            writer.Write(clip.ProgramMapPid, 16);
            writer.Write((uint)clip.Streams.Count, 8);
            writer.Write(0, 8);  // number_of_groups
            foreach (ClipStream stream in clip.Streams)
            {
                writer.Write(stream.Pid, 16);
                StreamAttributesCodec.WriteClipCodingInfo(writer, stream.Attributes);
            }
        }

        private static void WriteCpi(BitWriter writer, ClipInfo clip)
        {
            int lengthOffset = writer.Length;
            writer.Write(0, 32);
            writer.WriteZeros(12);
            writer.Write(1, 4); // CPI_type: EP_map

            // EP_map addresses are relative to this point, the byte after CPI_type (LB clpi_parse.c _parse_cpi).
            int epMapStart = writer.Length;
            List<(int FineIndex, EpMapEntry Entry)> coarse = BuildCoarse(clip.EpMap);
            writer.WriteZeros(8);
            writer.Write(1, 8); // number_of_stream_PID_entries
            writer.Write(clip.EpMapPid, 16);
            writer.WriteZeros(10);
            writer.Write((uint)clip.EpStreamType, 4);
            writer.Write((uint)coarse.Count, 16);
            writer.Write((uint)clip.EpMap.Count, 18);
            int streamAddressOffset = writer.Length;
            writer.Write(0, 32);
            AlignTo16(writer);

            int streamStart = writer.Length;
            writer.PatchUInt32(streamAddressOffset, (uint)(streamStart - epMapStart));
            writer.Write(0, 32); // EP_fine_table_start_address, patched
            foreach ((int fineIndex, EpMapEntry entry) in coarse)
            {
                writer.Write((uint)fineIndex, 18);
                writer.Write((uint)((entry.Pts >> 19) & 0x3FFF), 14);
                writer.Write(entry.Spn, 32);
            }

            AlignTo16(writer);
            writer.PatchUInt32(streamStart, (uint)(writer.Length - streamStart));
            foreach (EpMapEntry entry in clip.EpMap)
            {
                writer.WriteFlag(false); // is_angle_change_point
                writer.Write((uint)entry.EndPositionCode, 3);
                writer.Write((uint)((entry.Pts >> 9) & 0x7FF), 11);
                writer.Write(entry.Spn & 0x1FFFF, 17);
            }

            AlignTo16(writer);
            writer.PatchUInt32(lengthOffset, (uint)(writer.Length - lengthOffset - 4));
        }

        /// <summary>
        /// A new coarse entry starts whenever PTS &gt;&gt; 19 or SPN &amp; 0xFFFE0000 changes, exactly as tsMuxeR's
        /// <c>buildCoarseInfo</c>, so the reader can rebuild full PTS and SPN values.
        /// </summary>
        private static List<(int FineIndex, EpMapEntry Entry)> BuildCoarse(IReadOnlyList<EpMapEntry> entries)
        {
            List<(int, EpMapEntry)> result = [];
            ulong lastCoarsePts = 0;
            uint lastCoarseSpn = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                EpMapEntry entry = entries[i];
                if (i > 0 && (entry.Pts < entries[i - 1].Pts || entry.Spn <= entries[i - 1].Spn))
                {
                    throw new ArgumentException("EP map entries must ascend in PTS and SPN.", nameof(entries));
                }

                ulong coarsePts = entry.Pts >> 19;
                uint coarseSpn = entry.Spn & 0xFFFE0000;
                if (result.Count == 0 || coarsePts != lastCoarsePts || coarseSpn != lastCoarseSpn)
                {
                    result.Add((i, entry));
                }

                lastCoarsePts = coarsePts;
                lastCoarseSpn = coarseSpn;
            }

            return result;
        }

        private static void AlignTo16(BitWriter writer)
        {
            writer.AlignToByte();
            if (writer.Length % 2 != 0)
            {
                writer.WriteZeros(8);
            }
        }

        private static void AlignTo32(BitWriter writer)
        {
            writer.AlignToByte();
            while (writer.Length % 4 != 0)
            {
                writer.WriteZeros(8);
            }
        }
    }
}
