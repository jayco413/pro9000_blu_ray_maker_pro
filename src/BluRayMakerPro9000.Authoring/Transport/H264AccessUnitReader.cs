namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Splits an H.264 Annex B elementary stream into access units at access unit delimiters (NAL type 9), which
    /// BD-compliant encodes always carry (video-encoding.md section 3: AUD required; x264 --bluray-compat forces it).
    /// </summary>
    /// <remarks>
    /// The menu muxer sends each access unit with DTS = PTS, so it only accepts streams without B slices; the
    /// reader checks every slice_type (ITU-T H.264 7.3.3: first_mb_in_slice ue(v), slice_type ue(v)).
    /// </remarks>
    public static class H264AccessUnitReader
    {
        private const int NalSliceNonIdr = 1;
        private const int NalSliceIdr = 5;
        private const int NalSps = 7;
        private const int NalPps = 8;
        private const int NalAud = 9;

        /// <summary>Splits <paramref name="stream"/> into access units.</summary>
        /// <param name="stream">The Annex B elementary stream.</param>
        /// <param name="rejectBSlices">Throw if any B slice is present.</param>
        /// <exception cref="InvalidDataException">The stream has no AUDs, does not start with one, or has B slices when rejected.</exception>
        public static IReadOnlyList<H264AccessUnit> Split(byte[] stream, bool rejectBSlices = true)
        {
            ArgumentNullException.ThrowIfNull(stream);
            List<(int Start, int PayloadStart, int Type)> nals = FindNalUnits(stream);
            if (nals.Count == 0 || nals[0].Type != NalAud)
            {
                throw new InvalidDataException("The H.264 stream must start with an access unit delimiter (encode with AUD on).");
            }

            List<H264AccessUnit> units = [];
            int auStart = nals[0].Start;
            bool idr = false, sps = false, pps = false;
            for (int i = 0; i < nals.Count; i++)
            {
                (int start, int payload, int type) = nals[i];
                if (type == NalAud && i > 0)
                {
                    units.Add(new H264AccessUnit(auStart, start - auStart, idr, sps && pps));
                    auStart = start;
                    idr = sps = pps = false;
                }

                switch (type)
                {
                    case NalSliceIdr:
                        idr = true;
                        CheckSliceType(stream, payload, rejectBSlices, units.Count);
                        break;
                    case NalSliceNonIdr:
                        CheckSliceType(stream, payload, rejectBSlices, units.Count);
                        break;
                    case NalSps:
                        sps = true;
                        break;
                    case NalPps:
                        pps = true;
                        break;
                }
            }

            units.Add(new H264AccessUnit(auStart, stream.Length - auStart, idr, sps && pps));
            return units;
        }

        private static List<(int Start, int PayloadStart, int Type)> FindNalUnits(byte[] data)
        {
            List<(int, int, int)> result = [];
            int i = 0;
            while (i + 3 < data.Length)
            {
                if (data[i] == 0 && data[i + 1] == 0 && data[i + 2] == 1)
                {
                    // A 4-byte start code (00 00 00 01) belongs to the NAL it introduces.
                    int start = i > 0 && data[i - 1] == 0 ? i - 1 : i;
                    result.Add((start, i + 3, data[i + 3] & 0x1F));
                    i += 3;
                }
                else
                {
                    i++;
                }
            }

            return result;
        }

        private static void CheckSliceType(byte[] data, int nalPayloadStart, bool rejectBSlices, int accessUnitIndex)
        {
            // Read first_mb_in_slice and slice_type from the RBSP (skipping emulation prevention bytes).
            ExpGolombReader reader = new(data, nalPayloadStart + 1);
            reader.ReadUnsigned();
            uint sliceType = reader.ReadUnsigned() % 5;
            if (rejectBSlices && sliceType == 1)
            {
                throw new InvalidDataException(
                    $"Access unit {accessUnitIndex} has a B slice; menu clips must be encoded without B-frames (bframes=0).");
            }
        }
    }
}
