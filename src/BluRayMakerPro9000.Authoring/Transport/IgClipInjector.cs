using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Binary;
using BluRayMakerPro9000.Authoring.Graphics;

namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Adds an Interactive Graphics stream (PID 0x1400) to a finished BDAV clip (a tsMuxeR .m2ts) without touching any
    /// existing packet: the IG packets go into the arrival-time gaps between the clip's own packets, the PMT gains one
    /// stream entry and the CLPI gains the IG stream, the new packet count and EP-map SPNs that account for the inserted
    /// packets. Video, audio, PG, PCR and SIT packets keep their bytes, their order and their arrival time stamps, so
    /// A/V timing is unchanged by construction.
    /// </summary>
    /// <remarks>
    /// <para>Display sets (ADR-0004): an Epoch Start at the start of the clip, an Acquisition Point right after the EP
    /// entry of every chapter mark (a chapter jump reads from that SPN, so the display set is among the first packets
    /// read), and Acquisition Points every <see cref="IgInjectionOptions.IntervalSeconds"/> in between, so a seek,
    /// resume or trick-play exit picks the menu up within one interval. All share one composition number (an
    /// Acquisition Point repeats an unchanged composition).</para>
    /// <para>Arrival rules: an inserted packet keeps at least the clip's own smallest packet spacing to both neighbours
    /// (so the local transport rate never exceeds the rate tsMuxeR already used, itself under the 48 Mbit/s
    /// TS_recording_rate), IG packets are at least one 16 Mbit/s packet time apart (the menu muxer's per-PID cap, a
    /// stand-in for the licensed IG leak rate), a display set arrives only after the previous one is presented, and its
    /// last packet arrives at least <see cref="IgInjectionOptions.MarginTicks"/> before the ICS DTS. Timestamps come
    /// from <see cref="IgDisplaySetEncoder"/>; the ICS PTS is the target time (or later when no earlier gap fits),
    /// aligned to the video frame grid.</para>
    /// <para>STC of a packet = the last PCR before it plus the arrival-clock distance (both 27 MHz; tsMuxeR writes ATS =
    /// PCR mod 2^30). The 30-bit ATS is unwrapped while scanning.</para>
    /// </remarks>
    public static class IgClipInjector
    {
        /// <summary>The IG PID used for the in-film menu.</summary>
        public const ushort GraphicsPid = HdmvPids.FirstInteractiveGraphics;

        private const int SourcePacketSize = 192;
        private const int AlignedUnitPackets = 32;
        private const long AtsMask = 0x3FFFFFFF;
        private const int ChunkPackets = 8192;

        /// <summary>
        /// Injects the IG stream. <paramref name="input"/> must be seekable (it is read twice); <paramref name="output"/>
        /// receives the new clip.
        /// </summary>
        /// <param name="input">The original clip.</param>
        /// <param name="output">The new clip.</param>
        /// <param name="clip">The original clip's CLPI.</param>
        /// <param name="epochStart">The display set (Epoch Start; repeats are written as Acquisition Points).</param>
        /// <param name="chapterMarks">Chapter mark times (45 kHz, as in the playlist), each on an EP-map entry.</param>
        /// <param name="options">Scheduling options.</param>
        /// <returns>The new CLPI and the placement of every display set.</returns>
        /// <exception cref="InvalidDataException">The clip already has an IG stream, or its PSI/PCR is not as expected.</exception>
        /// <exception cref="InvalidOperationException">A display set cannot be placed.</exception>
        public static IgInjectionResult Inject(
            Stream input, Stream output, ClipInfo clip, IgDisplaySet epochStart, IReadOnlyList<uint> chapterMarks, IgInjectionOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(clip);
            ArgumentNullException.ThrowIfNull(epochStart);
            ArgumentNullException.ThrowIfNull(chapterMarks);
            options ??= IgInjectionOptions.Default;
            if (epochStart.Composition.State != CompositionState.EpochStart)
            {
                throw new ArgumentException("The first display set must be an Epoch Start.", nameof(epochStart));
            }

            if (clip.Streams.Any(s => s.Pid == GraphicsPid || s.Attributes.CodingType == StreamCodingType.InteractiveGraphics))
            {
                throw new InvalidDataException("The clip already carries an IG stream.");
            }

            ClipScan scan = ClipScan.Read(input, clip.PcrPid, clip.ProgramMapPid);
            if (scan.Count != clip.SourcePacketCount)
            {
                throw new InvalidDataException($"The clip has {scan.Count} source packets; its CLPI says {clip.SourcePacketCount}.");
            }

            byte[] pmtPayload = AddGraphicsToPmt(scan.PmtPayload, GraphicsPid);
            List<Insertion> insertions = [];
            List<IgDisplaySetPlacement> placements = Schedule(scan, clip, epochStart, chapterMarks, options, insertions);

            input.Seek(0, SeekOrigin.Begin);
            int padding = Write(input, output, scan, clip.ProgramMapPid, pmtPayload, insertions);
            long outputCount = scan.Count + insertions.Count + padding;

            List<EpMapEntry> epMap = clip.EpMap
                .Select(e => e with { Spn = checked((uint)(e.Spn + InsertedBefore(insertions, e.Spn))) })
                .ToList();
            ClipInfo newClip = clip with
            {
                SourcePacketCount = checked((uint)outputCount),
                Streams = [.. clip.Streams, new ClipStream(GraphicsPid, StreamAttributes.InteractiveGraphics(options.Language))],
                EpMap = epMap,
            };
            return new IgInjectionResult(newClip, scan.Count, outputCount, insertions.Count, padding, scan.MinimumSpacing, placements, pmtPayload);
        }

        /// <summary>
        /// Adds an IG elementary stream entry (stream_type 0x91, no descriptors) to a PMT packet payload (pointer field,
        /// section, 0xFF stuffing), after the existing entries. Checks the original CRC.
        /// </summary>
        /// <returns>The new 184-byte payload.</returns>
        public static byte[] AddGraphicsToPmt(ReadOnlySpan<byte> payload, ushort pid)
        {
            if (payload.Length != 184 || payload[0] != 0 || payload[1] != 0x02)
            {
                throw new InvalidDataException("The PMT packet does not start with a PMT section (pointer field 0, table_id 2).");
            }

            int sectionLength = ((payload[2] & 0x0F) << 8) | payload[3];
            int sectionEnd = 1 + 3 + sectionLength; // exclusive, CRC included
            if (sectionEnd > payload.Length || sectionLength < 13)
            {
                throw new InvalidDataException("The PMT section length is invalid.");
            }

            ReadOnlySpan<byte> section = payload[1..sectionEnd];
            uint crc = Crc32Mpeg2.Compute(section[..^4]);
            uint stored = (uint)((section[^4] << 24) | (section[^3] << 16) | (section[^2] << 8) | section[^1]);
            if (crc != stored)
            {
                throw new InvalidDataException("The PMT CRC is wrong.");
            }

            int programInfoLength = ((section[10] & 0x0F) << 8) | section[11];
            for (int p = 12 + programInfoLength; p < section.Length - 4;)
            {
                int esPid = ((section[p + 1] & 0x1F) << 8) | section[p + 2];
                if (esPid == pid)
                {
                    throw new InvalidDataException($"The PMT already lists PID 0x{pid:X4}.");
                }

                p += 5 + (((section[p + 3] & 0x0F) << 8) | section[p + 4]);
            }

            byte[] entry = [(byte)StreamCodingType.InteractiveGraphics, (byte)(0xE0 | (pid >> 8)), (byte)pid, 0xF0, 0x00];
            List<byte> body = [.. section[..^4], .. entry];
            int newLength = body.Count - 3 + 4;
            body[1] = (byte)((body[1] & 0xF0) | (newLength >> 8));
            body[2] = (byte)newLength;
            uint newCrc = Crc32Mpeg2.Compute([.. body]);
            body.AddRange([(byte)(newCrc >> 24), (byte)(newCrc >> 16), (byte)(newCrc >> 8), (byte)newCrc]);
            if (1 + body.Count > 184)
            {
                throw new InvalidDataException("The PMT with the IG entry no longer fits one packet.");
            }

            byte[] result = new byte[184];
            result.AsSpan().Fill(0xFF);
            result[0] = 0;
            body.ToArray().CopyTo(result, 1);
            return result;
        }

        /// <summary>
        /// Checks an injected clip against its original: every original packet present in order and unchanged (PMT
        /// packets carry <paramref name="expectedPmtPayload"/>), only IG packets inserted and null packets appended,
        /// arrival stamps ascending with at least the original's smallest spacing, every IG PES complete before its DTS,
        /// and every EP-map entry of <paramref name="newClip"/> on the first packet of a video PES.
        /// </summary>
        public static IgVerification Verify(Stream original, Stream injected, ClipInfo originalClip, ClipInfo newClip, ReadOnlySpan<byte> expectedPmtPayload)
        {
            ArgumentNullException.ThrowIfNull(original);
            ArgumentNullException.ThrowIfNull(injected);
            ArgumentNullException.ThrowIfNull(originalClip);
            ArgumentNullException.ThrowIfNull(newClip);
            byte[] pmt = expectedPmtPayload.ToArray();
            List<string> problems = [];
            void Problem(string text)
            {
                if (problems.Count < 50)
                {
                    problems.Add(text);
                }
            }

            BufferedStream a = new(original, 1 << 20);
            BufferedStream b = new(injected, 1 << 20);
            byte[] op = new byte[SourcePacketSize];
            byte[] np = new byte[SourcePacketSize];
            long originalIndex = 0, spn = 0, igPackets = 0, padding = 0, igPes = 0;
            long minSpacingOriginal = long.MaxValue, minSpacingNew = long.MaxValue;
            long minMargin = long.MaxValue;
            long? prevOriginalArrival = null, prevArrival = null;
            long originalUnwrapped = 0, unwrapped = 0;
            uint? prevOriginalAts = null, prevAts = null;
            long pcrArrival = 0, pcrValue = -1;
            bool originalDone = false;
            int epIndex = 0;
            List<EpMapEntry> ep = [.. newClip.EpMap];
            PesTracker tracker = new();
            int epochStarts = 0, acquisitionPoints = 0;

            bool ReadOriginal()
            {
                if (originalDone || !ReadExactly(a, op))
                {
                    originalDone = true;
                    return false;
                }

                uint ats = ReadAts(op);
                originalUnwrapped += prevOriginalAts is uint pa ? (ats - pa) & AtsMask : ats;
                prevOriginalAts = ats;
                if (prevOriginalArrival is long prev)
                {
                    minSpacingOriginal = Math.Min(minSpacingOriginal, originalUnwrapped - prev);
                }

                prevOriginalArrival = originalUnwrapped;
                return true;
            }

            bool haveOriginal = ReadOriginal();
            while (ReadExactly(b, np))
            {
                uint ats = ReadAts(np);
                unwrapped += prevAts is uint pa ? (ats - pa) & AtsMask : ats;
                prevAts = ats;
                if (prevArrival is long prev)
                {
                    minSpacingNew = Math.Min(minSpacingNew, unwrapped - prev);
                }

                prevArrival = unwrapped;
                int pid = Pid(np);
                if (TryReadPcr(np, out long pcr) && pid == newClip.PcrPid)
                {
                    pcrArrival = unwrapped;
                    pcrValue = pcr;
                }

                while (epIndex < ep.Count && ep[epIndex].Spn < spn)
                {
                    epIndex++;
                }

                if (epIndex < ep.Count && ep[epIndex].Spn == spn && (pid != newClip.EpMapPid || (np[5] & 0x40) == 0))
                {
                    Problem($"EP entry {epIndex} (SPN {spn}) is not on the first packet of a video PES.");
                }

                if (pid == GraphicsPid)
                {
                    igPackets++;
                    long stc = pcrValue < 0 ? -1 : pcrValue + (unwrapped - pcrArrival);
                    foreach (PesTracker.Completed pes in tracker.Add(np.AsSpan(4)))
                    {
                        igPes++;
                        if (pes.Dts is not long dts || stc < 0)
                        {
                            Problem($"IG PES at SPN {spn} has no DTS or no PCR before it.");
                            continue;
                        }

                        long margin = dts - ((stc + 846 + 299) / 300);
                        minMargin = Math.Min(minMargin, margin);
                        if (margin < 0)
                        {
                            Problem($"IG PES ending at SPN {spn} arrives {-margin} ticks after its DTS.");
                        }

                        if (pes.SegmentType == IgSegmentWriter.InteractiveCompositionSegmentType && pes.CompositionState is int state)
                        {
                            if (state == (int)CompositionState.EpochStart)
                            {
                                epochStarts++;
                            }
                            else if (state == (int)CompositionState.AcquisitionPoint)
                            {
                                acquisitionPoints++;
                            }
                        }
                    }
                }
                else if (haveOriginal)
                {
                    bool same = pid == originalClip.ProgramMapPid
                        ? op.AsSpan(0, 8).SequenceEqual(np.AsSpan(0, 8)) && np.AsSpan(8).SequenceEqual(pmt)
                        : op.AsSpan().SequenceEqual(np);
                    if (!same)
                    {
                        Problem($"Output SPN {spn} differs from original packet {originalIndex}.");
                    }

                    originalIndex++;
                    haveOriginal = ReadOriginal();
                }
                else if (pid == HdmvPids.Null)
                {
                    padding++;
                }
                else
                {
                    Problem($"Unexpected packet (PID 0x{pid:X4}) after the original clip ended, at SPN {spn}.");
                }

                spn++;
            }

            if (haveOriginal)
            {
                Problem($"The output ends before original packet {originalIndex}.");
            }

            if (spn != newClip.SourcePacketCount)
            {
                Problem($"The output has {spn} packets; the new CLPI says {newClip.SourcePacketCount}.");
            }

            if (spn % AlignedUnitPackets != 0)
            {
                Problem($"The output ({spn} packets) is not a whole number of 6144-byte aligned units.");
            }

            if (minSpacingNew < minSpacingOriginal)
            {
                Problem($"Arrival spacing {minSpacingNew} is below the original's smallest spacing {minSpacingOriginal}.");
            }

            if (epochStarts != 1)
            {
                Problem($"{epochStarts} Epoch Start display sets (want 1).");
            }

            return new IgVerification(problems, spn, originalIndex, igPackets, igPes, padding, epochStarts, acquisitionPoints,
                minMargin == long.MaxValue ? 0 : minMargin, minSpacingOriginal, minSpacingNew);
        }

        private static List<IgDisplaySetPlacement> Schedule(
            ClipScan scan, ClipInfo clip, IgDisplaySet epochStart, IReadOnlyList<uint> chapterMarks, IgInjectionOptions options, List<Insertion> insertions)
        {
            IgDecoderModel model = options.DecoderModel ?? IgDecoderModel.Conservative;
            IgDisplaySet repeat = InFilmMenuGraphics.AsAcquisitionPoint(epochStart);
            long lead = IgDisplaySetEncoder.DecodeLead(epochStart, model);
            long start = (long)clip.PresentationStart * 2;
            long end = (long)clip.PresentationEnd * 2;
            (long frameNum, long frameDen) = FrameGrid(clip);
            long transfer = scan.MinimumSpacing;
            long spacing = Math.Max(scan.MinimumSpacing, 1);

            // Two IG packets in one gap are neighbours too: they keep the clip's spacing as well as the IG rate cap.
            long igSpacing = Math.Max(spacing, (long)Math.Ceiling(27e6 * TsPacketBuilder.PacketSize * 8 / options.GraphicsRateBitsPerSecond));

            // Requests: (target PTS, first gap index allowed, at chapter, epoch start).
            // The Epoch Start goes after the first EP entry: playback starts reading at the PlayItem IN_time, i.e. at
            // that entry's aligned unit, so nothing the player needs may sit before it.
            int epochGap = Math.Max(scan.FirstPsiIndex, clip.EpMap.Count > 0 ? checked((int)clip.EpMap[0].Spn) : 0);
            List<(long Target, int FirstGap, bool Chapter, bool Epoch)> requests = [(start, epochGap, false, true)];
            List<long> chapterTimes = [];
            foreach (uint mark in chapterMarks.Distinct().Order())
            {
                long pts = (long)mark * 2;
                if (pts - start < 90000)
                {
                    continue; // the Epoch Start covers a mark at the start
                }

                EpMapEntry entry = clip.EpMap.FirstOrDefault(e => (long)e.Pts == pts)
                    ?? throw new InvalidDataException($"Chapter mark {mark} (45 kHz) is not on an EP-map entry.");
                requests.Add((pts, checked((int)entry.Spn), true, false));
                chapterTimes.Add(pts);
            }

            long interval = (long)Math.Round(options.IntervalSeconds * 90000);
            long exclusion = (long)Math.Round(options.ChapterExclusionSeconds * 90000);
            for (long t = start + interval; t < end - (interval / 2); t += interval)
            {
                if (chapterTimes.All(c => Math.Abs(c - t) >= exclusion))
                {
                    requests.Add((t, -1, false, false));
                }
            }

            requests.Sort((x, y) => x.Target.CompareTo(y.Target));
            int packetsPerSet = Packetize(IgDisplaySetEncoder.Encode(epochStart, Math.Max(start, lead + 1), model), new ContinuityCounters()).Count;
            ContinuityCounters counters = new();
            List<IgDisplaySetPlacement> placements = [];
            int nextGap = 0;
            long lastIgArrival = long.MinValue / 2;
            long? previousPts = null;
            foreach ((long target, int firstGap, bool atChapter, bool epoch) in requests)
            {
                int gap = firstGap >= 0 ? firstGap : scan.IndexAtStc(((target - lead - options.MarginTicks) * 300) - (options.SearchLeadTicks * 300));
                gap = Math.Max(gap, nextGap);

                // A display set arrives after the previous one is presented (one display set in the decoder at a time).
                long notBefore = lastIgArrival + igSpacing;
                if (previousPts is long presented)
                {
                    notBefore = Math.Max(notBefore, scan.ArrivalAtStc(presented * 300, gap) + 1);
                }

                List<(int Gap, long Arrival)> slots = [];
                long cursor = notBefore;
                while (slots.Count < packetsPerSet && gap < scan.Count - 1)
                {
                    long low = Math.Max(scan.Arrival[gap] + spacing, cursor);
                    long high = scan.Arrival[gap + 1] - spacing;
                    for (long arrival = low; arrival <= high && slots.Count < packetsPerSet; arrival += igSpacing)
                    {
                        slots.Add((gap, arrival));
                        cursor = arrival + igSpacing;
                    }

                    if (slots.Count < packetsPerSet)
                    {
                        gap++;
                    }
                }

                if (slots.Count < packetsPerSet)
                {
                    if (epoch)
                    {
                        throw new InvalidOperationException("No room for the Epoch Start display set.");
                    }

                    break; // the end of the clip: no further display set fits
                }

                long arrivalEnd = (scan.StcAt(slots[^1].Gap, slots[^1].Arrival) + transfer + 299) / 300;
                long pts = Math.Max(target, arrivalEnd + options.MarginTicks + lead);
                pts = AlignToFrame(pts, start, frameNum, frameDen);
                if (pts >= end)
                {
                    if (epoch)
                    {
                        throw new InvalidOperationException("The clip is too short for the Epoch Start display set.");
                    }

                    continue;
                }

                IReadOnlyList<GraphicsSegment> segments = IgDisplaySetEncoder.Encode(epoch ? epochStart : repeat, pts, model);
                List<byte[]> packets = Packetize(segments, counters);
                if (packets.Count != packetsPerSet)
                {
                    throw new InvalidOperationException($"A display set packetized to {packets.Count} packets, expected {packetsPerSet}.");
                }

                long icsDts = segments[0].Dts;
                long firstSpn = slots[0].Gap + 1 + insertions.Count;
                for (int i = 0; i < packets.Count; i++)
                {
                    insertions.Add(new Insertion(slots[i].Gap, slots[i].Arrival, packets[i]));
                }

                long firstArrival = scan.StcAt(slots[0].Gap, slots[0].Arrival) / 300;
                placements.Add(new IgDisplaySetPlacement(
                    epoch ? CompositionState.EpochStart : CompositionState.AcquisitionPoint, atChapter, target, pts, icsDts,
                    firstArrival, arrivalEnd, firstSpn, packets.Count, segments.Sum(s => s.Bytes.Length), icsDts - arrivalEnd));
                lastIgArrival = slots[^1].Arrival;
                previousPts = pts;
                nextGap = slots[^1].Gap;
            }

            return placements;
        }

        private static (long Numerator, long Denominator) FrameGrid(ClipInfo clip)
        {
            ClipStream? video = clip.Streams.FirstOrDefault(s => s.Attributes.IsVideo);
            return video is null ? (30000, 1001) : MenuClipMuxer.FrameRateFraction(video.Attributes.FrameRate);
        }

        private static long AlignToFrame(long pts, long start, long numerator, long denominator)
        {
            if (pts <= start)
            {
                return start;
            }

            long frame = (long)Math.Ceiling((pts - start) * (double)numerator / (90000.0 * denominator));
            long aligned = start + (frame * 90000 * denominator / numerator);
            while (aligned < pts)
            {
                frame++;
                aligned = start + (frame * 90000 * denominator / numerator);
            }

            return aligned;
        }

        private static List<byte[]> Packetize(IReadOnlyList<GraphicsSegment> segments, ContinuityCounters counters)
        {
            List<byte[]> packets = [];
            foreach (GraphicsSegment segment in segments)
            {
                byte[] pes = PesPacketBuilder.Graphics(segment.Bytes, segment.Pts, segment.Dts);
                packets.AddRange(TsPacketBuilder.Packetize(GraphicsPid, pes, counters));
            }

            return packets;
        }

        private static int Write(Stream input, Stream output, ClipScan scan, ushort pmtPid, byte[] pmtPayload, List<Insertion> insertions)
        {
            byte[] chunk = new byte[ChunkPackets * SourcePacketSize];
            // Not disposed: disposing a BufferedStream closes the caller's stream; it is flushed below.
            BufferedStream writer = new(output, 4 << 20);
            int next = 0;
            long index = 0;
            long lastArrival = 0;
            while (index < scan.Count)
            {
                int packets = (int)Math.Min(ChunkPackets, scan.Count - index);
                int bytes = packets * SourcePacketSize;
                if (!ReadExactly(input, chunk.AsSpan(0, bytes)))
                {
                    throw new InvalidDataException("The clip changed between the scan and the copy.");
                }

                for (int i = 0; i < packets; i++, index++)
                {
                    Span<byte> packet = chunk.AsSpan(i * SourcePacketSize, SourcePacketSize);
                    if (Pid(packet) == pmtPid)
                    {
                        pmtPayload.CopyTo(packet[8..]);
                    }

                    writer.Write(packet);
                    lastArrival = scan.Arrival[index];
                    while (next < insertions.Count && insertions[next].AfterIndex == index)
                    {
                        WritePacket(writer, insertions[next].Arrival, insertions[next].Packet);
                        lastArrival = insertions[next].Arrival;
                        next++;
                    }
                }
            }

            if (next != insertions.Count)
            {
                throw new InvalidOperationException("Not every IG packet was written.");
            }

            int padding = (int)((AlignedUnitPackets - ((scan.Count + insertions.Count) % AlignedUnitPackets)) % AlignedUnitPackets);
            for (int i = 0; i < padding; i++)
            {
                lastArrival += scan.MinimumSpacing;
                WritePacket(writer, lastArrival, TsPacketBuilder.Null());
            }

            writer.Flush();
            return padding;
        }

        private static void WritePacket(Stream writer, long arrival, byte[] packet)
        {
            uint ats = (uint)(arrival & AtsMask);
            Span<byte> header = [(byte)(ats >> 24), (byte)(ats >> 16), (byte)(ats >> 8), (byte)ats];
            writer.Write(header);
            writer.Write(packet);
        }

        private static long InsertedBefore(List<Insertion> insertions, uint spn)
        {
            // Insertions are sorted by AfterIndex; count those placed after a packet before spn.
            int lo = 0, hi = insertions.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (insertions[mid].AfterIndex < spn)
                {
                    lo = mid + 1;
                }
                else
                {
                    hi = mid;
                }
            }

            return lo;
        }

        internal static bool ReadExactly(Stream stream, Span<byte> buffer)
        {
            int total = 0;
            while (total < buffer.Length)
            {
                int n = stream.Read(buffer[total..]);
                if (n == 0)
                {
                    if (total == 0)
                    {
                        return false;
                    }

                    throw new InvalidDataException("The clip ends inside a source packet.");
                }

                total += n;
            }

            return true;
        }

        internal static uint ReadAts(ReadOnlySpan<byte> sourcePacket)
            => (uint)(((sourcePacket[0] << 24) | (sourcePacket[1] << 16) | (sourcePacket[2] << 8) | sourcePacket[3]) & AtsMask);

        internal static int Pid(ReadOnlySpan<byte> sourcePacket) => ((sourcePacket[5] & 0x1F) << 8) | sourcePacket[6];

        internal static bool TryReadPcr(ReadOnlySpan<byte> sourcePacket, out long pcr)
        {
            pcr = 0;
            ReadOnlySpan<byte> p = sourcePacket[4..];
            if (p[0] != 0x47 || (p[3] & 0x20) == 0 || p[4] < 7 || (p[5] & 0x10) == 0)
            {
                return false;
            }

            long pcrBase = ((long)p[6] << 25) | ((long)p[7] << 17) | ((long)p[8] << 9) | ((long)p[9] << 1) | ((long)p[10] >> 7);
            long extension = ((p[10] & 1L) << 8) | p[11];
            pcr = (pcrBase * 300) + extension;
            return true;
        }

        private sealed record Insertion(long AfterIndex, long Arrival, byte[] Packet);

        /// <summary>Arrival times and clock references of every packet of the original clip.</summary>
        private sealed class ClipScan
        {
            private readonly List<long> _pcrIndex = [];
            private readonly List<long> _pcrValue = [];

            private ClipScan(long count)
            {
                Count = count;
                Arrival = new long[count];
            }

            public long Count { get; }

            /// <summary>Unwrapped 27 MHz arrival time of each packet.</summary>
            public long[] Arrival { get; }

            public long MinimumSpacing { get; private set; } = long.MaxValue;

            public byte[] PmtPayload { get; private set; } = [];

            /// <summary>First gap after the first PAT, PMT and PCR.</summary>
            public int FirstPsiIndex { get; private set; }

            public static ClipScan Read(Stream input, ushort pcrPid, ushort pmtPid)
            {
                if (input.Length % SourcePacketSize != 0)
                {
                    throw new InvalidDataException("The clip is not a whole number of 192-byte source packets.");
                }

                ClipScan scan = new(input.Length / SourcePacketSize);
                input.Seek(0, SeekOrigin.Begin);
                byte[] chunk = new byte[ChunkPackets * SourcePacketSize];
                long index = 0;
                uint previousAts = 0;
                long unwrapped = 0;
                int firstPat = -1, firstPmt = -1, firstPcr = -1;
                while (index < scan.Count)
                {
                    int packets = (int)Math.Min(ChunkPackets, scan.Count - index);
                    if (!ReadExactly(input, chunk.AsSpan(0, packets * SourcePacketSize)))
                    {
                        throw new InvalidDataException("The clip ended early.");
                    }

                    for (int i = 0; i < packets; i++, index++)
                    {
                        ReadOnlySpan<byte> packet = chunk.AsSpan(i * SourcePacketSize, SourcePacketSize);
                        if (packet[4] != 0x47)
                        {
                            throw new InvalidDataException($"Missing sync byte at SPN {index}.");
                        }

                        uint ats = ReadAts(packet);
                        if (index > 0)
                        {
                            long delta = (ats - previousAts) & AtsMask;
                            unwrapped += delta;
                            scan.MinimumSpacing = Math.Min(scan.MinimumSpacing, delta);
                        }
                        else
                        {
                            unwrapped = ats;
                        }

                        previousAts = ats;
                        scan.Arrival[index] = unwrapped;
                        int pid = Pid(packet);
                        if (pid == GraphicsPid)
                        {
                            throw new InvalidDataException($"PID 0x{GraphicsPid:X4} is already used at SPN {index}.");
                        }

                        if (pid == 0 && firstPat < 0)
                        {
                            firstPat = (int)index;
                        }

                        if (pid == pmtPid)
                        {
                            if ((packet[7] & 0x30) != 0x10 || (packet[5] & 0x40) == 0)
                            {
                                throw new InvalidDataException($"The PMT packet at SPN {index} is not a single payload-only section packet.");
                            }

                            ReadOnlySpan<byte> payload = packet[8..];
                            if (firstPmt < 0)
                            {
                                firstPmt = (int)index;
                                scan.PmtPayload = payload.ToArray();
                            }
                            else if (!payload.SequenceEqual(scan.PmtPayload))
                            {
                                throw new InvalidDataException($"The PMT at SPN {index} differs from the first PMT; only constant PMTs are supported.");
                            }
                        }

                        if (pid == pcrPid && TryReadPcr(packet, out long pcr))
                        {
                            if (firstPcr < 0)
                            {
                                firstPcr = (int)index;
                            }

                            scan._pcrIndex.Add(index);
                            scan._pcrValue.Add(pcr);
                        }
                    }
                }

                if (firstPat < 0 || firstPmt < 0 || firstPcr < 0)
                {
                    throw new InvalidDataException("The clip lacks a PAT, PMT or PCR.");
                }

                if (scan.Count < 2)
                {
                    throw new InvalidDataException("The clip is too short.");
                }

                scan.FirstPsiIndex = Math.Max(firstPat, Math.Max(firstPmt, firstPcr));
                return scan;
            }

            /// <summary>STC (27 MHz) of an arrival time placed after packet <paramref name="index"/>.</summary>
            public long StcAt(long index, long arrival)
            {
                int k = LastPcrAtOrBefore(index);
                return _pcrValue[k] + (arrival - Arrival[_pcrIndex[k]]);
            }

            /// <summary>Arrival time at which the STC reaches <paramref name="stc27"/>, using the PCR in force at packet <paramref name="index"/>.</summary>
            public long ArrivalAtStc(long stc27, long index)
            {
                int k = LastPcrAtOrBefore(index);
                return Arrival[_pcrIndex[k]] + (stc27 - _pcrValue[k]);
            }

            /// <summary>The first packet index whose STC is at least <paramref name="stc27"/> (0 if all are later).</summary>
            public int IndexAtStc(long stc27)
            {
                long lo = 0, hi = Count - 1;
                while (lo < hi)
                {
                    long mid = (lo + hi) / 2;
                    if (StcAt(mid, Arrival[mid]) < stc27)
                    {
                        lo = mid + 1;
                    }
                    else
                    {
                        hi = mid;
                    }
                }

                return (int)lo;
            }

            private int LastPcrAtOrBefore(long index)
            {
                int i = _pcrIndex.BinarySearch(index);
                if (i < 0)
                {
                    i = ~i - 1;
                }

                return Math.Max(i, 0);
            }
        }

        /// <summary>Reassembles PES packets of one PID (header in the first packet, exact PES_packet_length).</summary>
        private sealed class PesTracker
        {
            private List<byte>? _buffer;
            private int _expected;
            private long? _dts;
            private byte[] _head = [];

            public record Completed(long? Dts, byte SegmentType, int? CompositionState);

            public IEnumerable<Completed> Add(ReadOnlySpan<byte> packet)
            {
                List<Completed> done = [];
                bool pusi = (packet[1] & 0x40) != 0;
                int offset = (packet[3] & 0x20) != 0 ? 5 + packet[4] : 4;
                if ((packet[3] & 0x10) == 0 || offset >= 188)
                {
                    return done;
                }

                ReadOnlySpan<byte> data = packet[offset..];
                if (pusi)
                {
                    int length = (data[4] << 8) | data[5];
                    int header = 9 + data[8];
                    // PTS-only PES (PDS, END): DTS = PTS.
                    _dts = (data[7] & 0x40) != 0 ? Timestamp(data[14..]) : (data[7] & 0x80) != 0 ? Timestamp(data[9..]) : null;
                    _expected = length + 6 - header;
                    _buffer = [.. data[header..]];
                }
                else if (_buffer is not null)
                {
                    _buffer.AddRange(data.ToArray());
                }

                if (_buffer is not null && _buffer.Count >= _expected)
                {
                    _head = [.. _buffer.Take(16)];
                    byte type = _head.Length > 0 ? _head[0] : (byte)0;

                    // ICS: type(1) length(2) width(2) height(2) rate(1) composition_number(2) state(2 bits)
                    int? state = type == IgSegmentWriter.InteractiveCompositionSegmentType && _head.Length > 10 ? _head[10] >> 6 : null;
                    done.Add(new Completed(_dts, type, state));
                    _buffer = null;
                }

                return done;
            }

            private static long Timestamp(ReadOnlySpan<byte> b)
                => ((long)(b[0] & 0x0E) << 29) | ((long)b[1] << 22) | ((long)(b[2] & 0xFE) << 14) | ((long)b[3] << 7) | ((long)b[4] >> 1);
        }
    }

    /// <summary>Options of <see cref="IgClipInjector"/>.</summary>
    /// <param name="IntervalSeconds">Acquisition Point spacing between chapter marks.</param>
    /// <param name="ChapterExclusionSeconds">A periodic display set this close to a chapter display set is dropped.</param>
    /// <param name="MarginTicks">Minimum time (90 kHz) between a display set's last packet and its ICS DTS.</param>
    /// <param name="GraphicsRateBitsPerSecond">Minimum spacing of IG packets as a rate (16 Mbit/s, as the menu muxer).</param>
    /// <param name="SearchLeadTicks">How far before its decode time a periodic display set starts looking for gaps.</param>
    /// <param name="DecoderModel">IG decoder rates for the segment timestamps.</param>
    /// <param name="Language">Language code of the IG stream (CLPI and STN).</param>
    public sealed record IgInjectionOptions(
        double IntervalSeconds = 5.0,
        double ChapterExclusionSeconds = 2.0,
        long MarginTicks = 900,
        double GraphicsRateBitsPerSecond = 16e6,
        long SearchLeadTicks = 45_000,
        IgDecoderModel? DecoderModel = null,
        string Language = "eng")
    {
        /// <summary>The defaults.</summary>
        public static IgInjectionOptions Default { get; } = new();
    }

    /// <summary>Where one display set went.</summary>
    /// <param name="State">Epoch Start or Acquisition Point.</param>
    /// <param name="AtChapter">Placed for a chapter mark.</param>
    /// <param name="TargetPts">Wanted presentation time (90 kHz).</param>
    /// <param name="Pts">ICS PTS.</param>
    /// <param name="IcsDts">ICS DTS.</param>
    /// <param name="FirstArrival">STC (90 kHz) of the first packet's arrival.</param>
    /// <param name="LastArrival">STC (90 kHz) by which the last packet has arrived.</param>
    /// <param name="FirstSpn">SPN of the first packet in the new clip.</param>
    /// <param name="Packets">Transport packets.</param>
    /// <param name="Bytes">Segment bytes.</param>
    /// <param name="MarginTicks">ICS DTS minus the last arrival (90 kHz).</param>
    public sealed record IgDisplaySetPlacement(
        CompositionState State,
        bool AtChapter,
        long TargetPts,
        long Pts,
        long IcsDts,
        long FirstArrival,
        long LastArrival,
        long FirstSpn,
        int Packets,
        int Bytes,
        long MarginTicks);

    /// <summary>The result of <see cref="IgClipInjector.Inject"/>.</summary>
    /// <param name="ClipInfo">The new CLPI.</param>
    /// <param name="InputPackets">Source packets read.</param>
    /// <param name="OutputPackets">Source packets written.</param>
    /// <param name="GraphicsPackets">IG packets inserted.</param>
    /// <param name="PaddingPackets">Null packets appended for 6144-byte alignment.</param>
    /// <param name="MinimumSpacing">The original clip's smallest arrival spacing (27 MHz), kept by every insertion.</param>
    /// <param name="DisplaySets">Every display set placed.</param>
    /// <param name="PmtPayload">The new PMT packet payload (for <see cref="IgClipInjector.Verify"/>).</param>
    public sealed record IgInjectionResult(
        ClipInfo ClipInfo,
        long InputPackets,
        long OutputPackets,
        int GraphicsPackets,
        int PaddingPackets,
        long MinimumSpacing,
        IReadOnlyList<IgDisplaySetPlacement> DisplaySets,
        byte[] PmtPayload);

    /// <summary>The result of <see cref="IgClipInjector.Verify"/>.</summary>
    /// <param name="Problems">Everything wrong (empty when the clip is good; capped at 50).</param>
    /// <param name="OutputPackets">Packets in the injected clip.</param>
    /// <param name="OriginalPackets">Original packets matched.</param>
    /// <param name="GraphicsPackets">IG packets.</param>
    /// <param name="GraphicsPes">Complete IG PES packets (segments).</param>
    /// <param name="PaddingPackets">Trailing null packets.</param>
    /// <param name="EpochStarts">Epoch Start ICS count.</param>
    /// <param name="AcquisitionPoints">Acquisition Point ICS count.</param>
    /// <param name="MinimumMarginTicks">Smallest DTS minus arrival over all IG segments (90 kHz).</param>
    /// <param name="OriginalMinimumSpacing">Smallest arrival spacing of the original (27 MHz).</param>
    /// <param name="MinimumSpacing">Smallest arrival spacing of the injected clip (27 MHz).</param>
    public sealed record IgVerification(
        IReadOnlyList<string> Problems,
        long OutputPackets,
        long OriginalPackets,
        long GraphicsPackets,
        long GraphicsPes,
        long PaddingPackets,
        int EpochStarts,
        int AcquisitionPoints,
        long MinimumMarginTicks,
        long OriginalMinimumSpacing,
        long MinimumSpacing)
    {
        /// <summary>Gets whether no problem was found.</summary>
        public bool Ok => Problems.Count == 0;
    }
}
