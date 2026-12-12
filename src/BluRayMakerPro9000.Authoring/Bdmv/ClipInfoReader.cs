using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Reads the parts of a CLPI the authoring pipeline needs from clips muxed by other tools (tsMuxeR feature
    /// titles): source packet count, presentation times, program streams and the EP_map of the first PID.
    /// </summary>
    /// <remarks>
    /// Mirrors libbluray <c>bdnav/clpi_parse.c</c>. Only the first ATC/STC sequence and the first program are
    /// read; a clip with more is rejected so a multi-STC clip is never silently mis-described.
    /// </remarks>
    public static class ClipInfoReader
    {
        /// <summary>Parses <paramref name="data"/>.</summary>
        /// <exception cref="InvalidDataException">The data is not a single-sequence CLPI this reader understands.</exception>
        public static ClipInfo Read(byte[] data)
        {
            BitReader reader = new(data);
            if (reader.ReadAscii(4) != "HDMV")
            {
                throw new InvalidDataException("Not a clip information file (missing HDMV signature).");
            }

            reader.ReadAscii(4);
            int sequenceStart = (int)reader.Read(32);
            int programStart = (int)reader.Read(32);
            int cpiStart = (int)reader.Read(32);

            reader.SeekByte(40 + 4 + 2);
            reader.Read(8); // clip_stream_type
            int applicationType = (int)reader.Read(8);
            reader.Skip(32);
            uint recordingRate = reader.Read(32);
            uint packetCount = reader.Read(32);

            reader.SeekByte(sequenceStart + 4 + 1);
            if (reader.Read(8) != 1)
            {
                throw new InvalidDataException("Only clips with one ATC sequence are supported.");
            }

            reader.Skip(32);
            if (reader.Read(8) != 1)
            {
                throw new InvalidDataException("Only clips with one STC sequence are supported.");
            }

            reader.Skip(8);
            ushort pcrPid = (ushort)reader.Read(16);
            reader.Skip(32);
            uint presentationStart = reader.Read(32);
            uint presentationEnd = reader.Read(32);

            reader.SeekByte(programStart + 4 + 1);
            if (reader.Read(8) != 1)
            {
                throw new InvalidDataException("Only clips with one program sequence are supported.");
            }

            reader.Skip(32);
            ushort pmtPid = (ushort)reader.Read(16);
            int streamCount = (int)reader.Read(8);
            reader.Skip(8);
            List<ClipStream> streams = [];
            for (int i = 0; i < streamCount; i++)
            {
                ushort pid = (ushort)reader.Read(16);
                streams.Add(new ClipStream(pid, StreamAttributesCodec.ReadClipCodingInfo(reader)));
            }

            (ushort epPid, int epType, List<EpMapEntry> entries) = ReadEpMap(reader, cpiStart);
            return new ClipInfo(
                packetCount, presentationStart, presentationEnd, streams, epPid, entries,
                recordingRate, pcrPid, pmtPid, applicationType, epType);
        }

        private static (ushort Pid, int Type, List<EpMapEntry> Entries) ReadEpMap(BitReader reader, int cpiStart)
        {
            reader.SeekByte(cpiStart);
            if (reader.Read(32) == 0)
            {
                return (0, 0, []);
            }

            reader.Skip(12);
            reader.Read(4);
            int epMapStart = reader.BytePosition;
            reader.Skip(8);
            int pidCount = (int)reader.Read(8);
            if (pidCount == 0)
            {
                return (0, 0, []);
            }

            ushort pid = (ushort)reader.Read(16);
            reader.Skip(10);
            int type = (int)reader.Read(4);
            int coarseCount = (int)reader.Read(16);
            int fineCount = (int)reader.Read(18);
            int streamStart = epMapStart + (int)reader.Read(32);

            reader.SeekByte(streamStart);
            int fineStart = streamStart + (int)reader.Read(32);
            var coarse = new (int FineRef, uint Pts, uint Spn)[coarseCount];
            for (int i = 0; i < coarseCount; i++)
            {
                coarse[i] = ((int)reader.Read(18), reader.Read(14), reader.Read(32));
            }

            reader.SeekByte(fineStart);
            List<EpMapEntry> entries = [];
            int coarseIndex = 0;
            for (int i = 0; i < fineCount; i++)
            {
                reader.ReadFlag();
                int endCode = (int)reader.Read(3);
                uint finePts = reader.Read(11);
                uint fineSpn = reader.Read(17);
                while (coarseIndex + 1 < coarseCount && coarse[coarseIndex + 1].FineRef <= i)
                {
                    coarseIndex++;
                }

                // PTS bit 19 is in both halves; rebuild as libbluray does (clpi_parse.c:489-490, 555), in 90 kHz.
                ulong pts = ((ulong)(coarse[coarseIndex].Pts & ~1u) << 19) + ((ulong)finePts << 9);
                uint spn = (coarse[coarseIndex].Spn & ~0x1FFFFu) + fineSpn;
                entries.Add(new EpMapEntry(pts, spn, endCode));
            }

            return (pid, type, entries);
        }
    }
}
