using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Tests.TestSupport
{
    /// <summary>
    /// A tsMuxeR-shaped title clip without IG for the injector tests: PAT, PMT (H.264 + one PG), SIT and PCR at the
    /// start and PAT/PMT/PCR every 100 packets, video packets with a PES start once per second (the EP entries), arrival
    /// stamps alternating between a tight and a wide spacing (ATS = PCR mod 2^30, as tsMuxeR), 6144-byte aligned.
    /// Payloads are filler: the injector never looks inside video packets.
    /// </summary>
    internal static class SyntheticClip
    {
        public const long FirstPts = 54_000_000;
        public const long TightSpacing = 1200;
        public const long WideSpacing = 20000;

        public static (byte[] M2ts, ClipInfo Clip) Build(int seconds)
        {
            long stc = (FirstPts - 45_000) * 300; // first packet half a second before the first picture
            List<(long Clock, byte[] Packet)> packets = [];
            ContinuityCounters counters = new();
            byte[] pmt = ProgramTables.Pmt(
            [
                new PmtStream((byte)StreamCodingType.H264, HdmvPids.Video,
                    ProgramTables.HdmvVideoDescriptor(VideoFormat.Format1080i, FrameRate.Rate2997, AspectRatio.Ratio16By9)),
                new PmtStream((byte)StreamCodingType.PresentationGraphics, HdmvPids.FirstPresentationGraphics, []),
            ]);
            long clock = stc;
            int n = 0;
            void Emit(byte[] packet)
            {
                packets.Add((clock, packet));
                clock += n++ % 2 == 0 ? TightSpacing : WideSpacing;
            }

            void Psi()
            {
                Emit(TsPacketBuilder.PsiPacket(HdmvPids.Pat, ProgramTables.Pat(), counters));
                Emit(TsPacketBuilder.PsiPacket(HdmvPids.Pmt, pmt, counters));
                Emit(TsPacketBuilder.Pcr(HdmvPids.Pcr, clock, counters));
            }

            Emit(TsPacketBuilder.PsiPacket(HdmvPids.Pat, ProgramTables.Pat(), counters));
            Emit(TsPacketBuilder.PsiPacket(HdmvPids.Pmt, pmt, counters));
            Emit(TsPacketBuilder.PsiPacket(HdmvPids.Sit, ProgramTables.Sit(), counters));
            Emit(TsPacketBuilder.Pcr(HdmvPids.Pcr, clock, counters));
            List<EpMapEntry> ep = [];
            long endPts = FirstPts + (seconds * 90_000L);
            int nextSecond = 0;
            while (clock / 300 < endPts - 30_000)
            {
                if (packets.Count % 100 == 0)
                {
                    Psi();
                    continue;
                }

                // A picture is sent 0.4 s before its PTS: start a PES when the next whole second is 0.4 s away.
                long pts = FirstPts + (nextSecond * 90_000L);
                bool start = clock / 300 >= pts - 36_000 && pts < endPts;
                byte[] packet = new byte[188];
                packet[0] = 0x47;
                packet[1] = (byte)((start ? 0x40 : 0) | (HdmvPids.Video >> 8));
                packet[2] = HdmvPids.Video & 0xFF;
                packet[3] = (byte)(0x10 | counters.Next(HdmvPids.Video));
                packet.AsSpan(4).Fill((byte)(packets.Count & 0xFF));
                if (start)
                {
                    ep.Add(new EpMapEntry((ulong)pts, (uint)packets.Count, 1));
                    nextSecond++;
                }

                Emit(packet);
            }

            while (packets.Count % 32 != 0)
            {
                Emit(TsPacketBuilder.Null());
            }

            byte[] m2ts = new byte[packets.Count * 192];
            for (int i = 0; i < packets.Count; i++)
            {
                uint ats = (uint)(packets[i].Clock & 0x3FFFFFFF);
                m2ts[i * 192] = (byte)(ats >> 24);
                m2ts[(i * 192) + 1] = (byte)(ats >> 16);
                m2ts[(i * 192) + 2] = (byte)(ats >> 8);
                m2ts[(i * 192) + 3] = (byte)ats;
                packets[i].Packet.CopyTo(m2ts, (i * 192) + 4);
            }

            ClipInfo clip = new(
                (uint)packets.Count,
                (uint)(FirstPts / 2),
                (uint)(endPts / 2),
                [
                    new ClipStream(HdmvPids.Video, StreamAttributes.H264Video(VideoFormat.Format1080i, FrameRate.Rate2997)),
                    new ClipStream(HdmvPids.FirstPresentationGraphics, StreamAttributes.PresentationGraphics("eng")),
                ],
                HdmvPids.Video,
                ep);
            return (m2ts, clip);
        }
    }
}
