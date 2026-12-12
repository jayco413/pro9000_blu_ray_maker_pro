using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;

namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Muxes a menu clip (H.264 video + AC-3 audio + one IG stream) into a BDAV MPEG-2 transport stream (.m2ts) and
    /// computes its CLPI. tsMuxeR cannot carry IG (bdmv-file-formats.md section 3.5), so menu clips are muxed here.
    /// </summary>
    /// <remarks>
    /// Stream layout (interactive-graphics.md section 7 recipe; bdmv-file-formats.md section 6): PAT, PMT (HDMV
    /// descriptors), SIT, PCR on its own PID 0x1001, video 0x1011, audio 0x1100, IG 0x1400; 192-byte source packets
    /// with a 30-bit ATS equal to the 27 MHz arrival clock (so ATS == PCR mod 2^30 at PCR packets, as tsMuxeR);
    /// one STC; padded with null packets to a multiple of 32 packets (6144 bytes).
    /// <para>
    /// Scheduling is a deterministic earliest-deadline-first loop: every PES has a deadline (its DTS, or PTS for
    /// audio) and an earliest send time (deadline minus a per-stream lead); packets are spaced at the mux rate and at
    /// a per-PID cap for audio and IG. The IG display set is sent first and timed with
    /// <see cref="IgDisplaySetEncoder"/> so the menu is presented with the first video frame. The preroll (first
    /// packet to first PTS) grows until every PES arrives before its deadline.
    /// </para>
    /// </remarks>
    public static class MenuClipMuxer
    {
        private const int SourcePacketSize = 192;
        private const int AlignedUnitPackets = 32;
        private const long RequiredMarginTicks = 900; // 10 ms safety margin between arrival and decode
        private const int MaxAttempts = 32;

        /// <summary>Muxes <paramref name="source"/>.</summary>
        /// <exception cref="InvalidDataException">An elementary stream is unsuitable (B-frames, no AUDs, not AC-3...).</exception>
        /// <exception cref="InvalidOperationException">No schedule meets every deadline.</exception>
        public static MuxedClip Mux(MenuClipSource source, MenuClipMuxOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(source);
            options ??= MenuClipMuxOptions.Default;
            IgDecoderModel model = options.DecoderModel ?? IgDecoderModel.Conservative;
            (long frameNum, long frameDen) = FrameRateFraction(source.FrameRate);

            IReadOnlyList<H264AccessUnit> units = H264AccessUnitReader.Split(source.Video);
            if (!units[0].IsIdr || !units[0].HasParameterSets)
            {
                throw new InvalidDataException("The menu video must start with an IDR access unit carrying SPS and PPS.");
            }

            if (units.Any(u => u.IsIdr && !u.HasParameterSets))
            {
                throw new InvalidDataException("Every IDR of a menu clip must repeat SPS/PPS so playback can start at any entry point.");
            }

            IReadOnlyList<Ac3Frame> audioFrames = Ac3FrameReader.Split(source.Ac3Audio);
            if (audioFrames.Count == 0)
            {
                throw new InvalidDataException("The menu audio stream is empty.");
            }

            long firstPts = options.FirstPts;
            long videoEnd = firstPts + VideoPts(units.Count, frameNum, frameDen);
            IReadOnlyList<GraphicsSegment> segments = IgDisplaySetEncoder.Encode(source.Menu, firstPts, model);

            ContinuityCounters pesCounters = new();
            List<MuxPes> video = [];
            for (int i = 0; i < units.Count; i++)
            {
                H264AccessUnit unit = units[i];
                long pts = firstPts + VideoPts(i, frameNum, frameDen);
                byte[] pes = PesPacketBuilder.Video(source.Video.AsSpan(unit.Offset, unit.Length), pts, pts);
                video.Add(new MuxPes(
                    TsPacketBuilder.Packetize(HdmvPids.Video, pes, pesCounters), pts,
                    (pts - options.VideoMaxLeadTicks) * 300, pts, unit.IsIdr, unit.Length));
            }

            List<MuxPes> audio = [];
            for (int i = 0; i < audioFrames.Count; i++)
            {
                Ac3Frame frame = audioFrames[i];
                long pts = firstPts + ((long)i * Ac3Frame.DurationTicks);
                byte[] pes = PesPacketBuilder.Ac3(source.Ac3Audio.AsSpan(frame.Offset, frame.Length), pts);
                audio.Add(new MuxPes(
                    TsPacketBuilder.Packetize(HdmvPids.FirstAudio, pes, pesCounters), pts,
                    (pts - options.AudioMaxLeadTicks) * 300, pts, false, frame.Length));
            }

            List<MuxPes> graphics = [];
            foreach (GraphicsSegment segment in segments)
            {
                byte[] pes = PesPacketBuilder.Graphics(segment.Bytes, segment.Pts, segment.Dts);
                graphics.Add(new MuxPes(
                    TsPacketBuilder.Packetize(HdmvPids.FirstInteractiveGraphics, pes, pesCounters), segment.Dts,
                    long.MinValue / 2, segment.Pts, false, segment.Bytes.Length));
            }

            List<PmtStream> pmtStreams =
            [
                new((byte)StreamCodingType.H264, HdmvPids.Video,
                    ProgramTables.HdmvVideoDescriptor(source.VideoFormat, source.FrameRate, source.AspectRatio)),
                new((byte)StreamCodingType.Ac3, HdmvPids.FirstAudio, ProgramTables.Ac3Descriptors(audioFrames[0])),

                // NOTE: no ES descriptor for IG; tsMuxeR has no IG path to copy and libbluray ignores the PMT (UNVERIFIED).
                new((byte)StreamCodingType.InteractiveGraphics, HdmvPids.FirstInteractiveGraphics, []),
            ];

            long packetInterval = (long)Math.Ceiling(27e6 * TsPacketBuilder.PacketSize * 8 / options.MuxRateBitsPerSecond);
            long graphicsBytes = segments.Sum(s => (long)s.Bytes.Length + 20);
            long preroll = IgDisplaySetEncoder.DecodeLead(source.Menu, model)
                + (long)Math.Ceiling(graphicsBytes * 8 * 90000.0 / options.GraphicsRateBitsPerSecond) + 9000;

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                ScheduleResult result = Schedule(
                    [video, audio, graphics], options, pmtStreams, firstPts - preroll, packetInterval,
                    [0, Spacing(options.AudioRateBitsPerSecond), Spacing(options.GraphicsRateBitsPerSecond)]);
                if (result.MinimumMarginTicks >= RequiredMarginTicks)
                {
                    return Finish(source, video, result, firstPts, videoEnd, preroll);
                }

                preroll += RequiredMarginTicks - result.MinimumMarginTicks + 900;
            }

            throw new InvalidOperationException("Could not schedule the menu clip so every stream meets its decode deadline.");
        }

        /// <summary>The coded frame rate of a BD frame-rate code as a fraction (1080i/480i code 4 = 30000/1001 frames).</summary>
        public static (long Numerator, long Denominator) FrameRateFraction(FrameRate rate)
        {
            return rate switch
            {
                FrameRate.Rate23976 => (24000, 1001),
                FrameRate.Rate24 => (24, 1),
                FrameRate.Rate25 => (25, 1),
                FrameRate.Rate2997 => (30000, 1001),
                FrameRate.Rate50 => (50, 1),
                FrameRate.Rate5994 => (60000, 1001),
                _ => throw new ArgumentOutOfRangeException(nameof(rate), rate, "Unsupported frame rate."),
            };
        }

        private static long VideoPts(long frameIndex, long numerator, long denominator)
            => frameIndex * 90000 * denominator / numerator;

        private static long Spacing(double bitsPerSecond)
            => (long)Math.Ceiling(27e6 * TsPacketBuilder.PacketSize * 8 / bitsPerSecond);

        private static ScheduleResult Schedule(
            IReadOnlyList<List<MuxPes>> queues, MenuClipMuxOptions options, IReadOnlyList<PmtStream> pmtStreams,
            long startPts, long packetInterval, IReadOnlyList<long> spacings)
        {
            ushort[] pids = [HdmvPids.Video, HdmvPids.FirstAudio, HdmvPids.FirstInteractiveGraphics];
            List<MuxStream> streams = [];
            for (int i = 0; i < queues.Count; i++)
            {
                foreach (MuxPes pes in queues[i])
                {
                    pes.NextPacket = 0;
                    pes.FirstSpn = -1;
                }

                streams.Add(new MuxStream(pids[i], queues[i], spacings[i]));
            }

            ContinuityCounters psiCounters = new();
            byte[] pat = ProgramTables.Pat();
            byte[] pmt = ProgramTables.Pmt(pmtStreams);
            byte[] sit = ProgramTables.Sit();
            List<(long Clock, byte[] Packet)> output = [];
            long clock = startPts * 300;
            long nextPcr = clock;
            long nextSit = clock;

            void Emit(byte[] packet)
            {
                output.Add((clock, packet));
                clock += packetInterval;
            }

            while (true)
            {
                if (clock >= nextPcr)
                {
                    Emit(TsPacketBuilder.PsiPacket(HdmvPids.Pat, pat, psiCounters));
                    Emit(TsPacketBuilder.PsiPacket(HdmvPids.Pmt, pmt, psiCounters));
                    if (clock >= nextSit)
                    {
                        Emit(TsPacketBuilder.PsiPacket(HdmvPids.Sit, sit, psiCounters));
                        nextSit = clock + (options.SitIntervalTicks * 300);
                    }

                    nextPcr = clock + (options.PcrIntervalTicks * 300);
                    Emit(TsPacketBuilder.Pcr(HdmvPids.Pcr, clock, psiCounters));
                }

                MuxStream? chosen = null;
                long nextReady = long.MaxValue;
                bool anyPending = false;
                foreach (MuxStream stream in streams)
                {
                    MuxPes? pes = stream.Current;
                    if (pes is null)
                    {
                        continue;
                    }

                    anyPending = true;
                    long ready = Math.Max(pes.Earliest, stream.LastPacketTime + stream.PacketSpacing);
                    if (ready <= clock)
                    {
                        if (chosen is null || pes.Deadline < chosen.Current!.Deadline)
                        {
                            chosen = stream;
                        }
                    }
                    else
                    {
                        nextReady = Math.Min(nextReady, ready);
                    }
                }

                if (!anyPending)
                {
                    break;
                }

                if (chosen is null)
                {
                    // Nothing may be sent yet: let arrival time pass (no null packets; the ATS carries the gap).
                    clock = Math.Min(nextReady, nextPcr);
                    continue;
                }

                MuxPes current = chosen.Current!;
                if (current.NextPacket == 0)
                {
                    current.FirstSpn = output.Count;
                }

                chosen.LastPacketTime = clock;
                current.LastArrival = clock;
                Emit(current.Packets[current.NextPacket++]);
                if (current.NextPacket == current.Packets.Count)
                {
                    chosen.Index++;
                }
            }

            while (output.Count % AlignedUnitPackets != 0)
            {
                Emit(TsPacketBuilder.Null());
            }

            long minimumMargin = long.MaxValue;
            foreach (MuxPes pes in queues.SelectMany(q => q))
            {
                long margin = ((pes.Deadline * 300) - (pes.LastArrival + packetInterval)) / 300;
                minimumMargin = Math.Min(minimumMargin, margin);
            }

            return new ScheduleResult(output, minimumMargin);
        }

        private static MuxedClip Finish(
            MenuClipSource source, List<MuxPes> video, ScheduleResult result,
            long firstPts, long videoEnd, long preroll)
        {
            byte[] m2ts = new byte[result.Packets.Count * SourcePacketSize];
            for (int i = 0; i < result.Packets.Count; i++)
            {
                (long clock, byte[] packet) = result.Packets[i];
                uint ats = (uint)(clock & 0x3FFFFFFF); // copy_permission_indicator 00 + 30-bit ATS
                int offset = i * SourcePacketSize;
                m2ts[offset] = (byte)(ats >> 24);
                m2ts[offset + 1] = (byte)(ats >> 16);
                m2ts[offset + 2] = (byte)(ats >> 8);
                m2ts[offset + 3] = (byte)ats;
                packet.CopyTo(m2ts, offset + 4);
            }

            List<EpMapEntry> epMap = video
                .Where(p => p.IsRandomAccess)
                .Select(p => new EpMapEntry((ulong)p.Pts, (uint)p.FirstSpn, EpMapEntry.EndPositionCodeFor(p.AccessUnitBytes)))
                .ToList();

            Ac3Frame firstAudio = Ac3FrameReader.Split(source.Ac3Audio)[0];
            StreamAttributes videoAttributes = StreamAttributes.H264Video(source.VideoFormat, source.FrameRate, source.AspectRatio);
            StreamAttributes audioAttributes = StreamAttributes.Audio(
                StreamCodingType.Ac3,
                firstAudio.Acmod == 1 ? AudioPresentationType.Mono : firstAudio.Acmod == 2 ? AudioPresentationType.Stereo : AudioPresentationType.MultiChannel,
                SamplingFrequency.Khz48,
                source.AudioLanguage);
            StreamAttributes menuAttributes = StreamAttributes.InteractiveGraphics(source.MenuLanguage);

            ClipInfo clip = new(
                (uint)result.Packets.Count,
                (uint)(firstPts / 2),
                (uint)(videoEnd / 2),
                [
                    new ClipStream(HdmvPids.Video, videoAttributes),
                    new ClipStream(HdmvPids.FirstAudio, audioAttributes),
                    new ClipStream(HdmvPids.FirstInteractiveGraphics, menuAttributes),
                ],
                HdmvPids.Video,
                epMap);

            StreamNumberTable stn = new(
                [new StreamEntry(HdmvPids.Video, videoAttributes)],
                [new StreamEntry(HdmvPids.FirstAudio, audioAttributes)],
                [],
                [new StreamEntry(HdmvPids.FirstInteractiveGraphics, menuAttributes)]);

            return new MuxedClip(m2ts, clip, stn, preroll, result.MinimumMarginTicks);
        }
    }
}
