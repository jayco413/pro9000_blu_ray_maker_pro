using BluRayMakerPro9000.Authoring.Binary;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// Serializes IG segments: ICS (0x18), PDS (0x14), ODS (0x15) and END (0x80), fragmenting ICS and ODS that do
    /// not fit one PES packet.
    /// </summary>
    /// <remarks>
    /// Syntax: interactive-graphics.md sections 2-4 (libbluray <c>ig_decode.c</c>, <c>pg_decode.c</c>,
    /// <c>graphics_processor.c</c>). Fragment continuations repeat the 9 header bytes after the segment header for
    /// ICS (libbluray joins at <c>data_pos = 12</c>) and the 4 bytes id/version/sequence for ODS
    /// (<c>data_pos = 7</c>). Segment payloads are capped so that one segment plus a PES header with PTS and DTS
    /// fits PES_packet_length (65535): 3 + 10 + 3 + payload.
    /// </remarks>
    public static class IgSegmentWriter
    {
        /// <summary>PDS segment type.</summary>
        public const byte PaletteSegmentType = 0x14;

        /// <summary>ODS segment type.</summary>
        public const byte ObjectSegmentType = 0x15;

        /// <summary>ICS segment type.</summary>
        public const byte InteractiveCompositionSegmentType = 0x18;

        /// <summary>END segment type.</summary>
        public const byte EndSegmentType = 0x80;

        /// <summary>The largest segment payload that still fits one PES packet with PTS and DTS.</summary>
        public const int MaxSegmentPayload = 65535 - 3 - 10 - 3;

        /// <summary>Writes the ICS, split into fragments if the composition is larger than one segment.</summary>
        public static IReadOnlyList<byte[]> WriteIcs(InteractiveComposition composition)
        {
            ArgumentNullException.ThrowIfNull(composition);
            byte[] body = WriteInteractiveCompositionBody(composition);

            BitWriter header = new();
            header.Write(composition.Width, 16);
            header.Write(composition.Height, 16);
            header.Write((uint)composition.FrameRate, 4);
            header.WriteZeros(4);
            header.Write(composition.CompositionNumber, 16);
            header.Write((uint)composition.State, 2);
            header.WriteZeros(6);
            byte[] descriptors = header.ToArray(); // 8 bytes; the sequence descriptor follows

            List<byte[]> fragments = [];
            int firstChunk = MaxSegmentPayload - descriptors.Length - 1 - 3;
            int nextChunk = MaxSegmentPayload - descriptors.Length - 1;
            int offset = 0;
            do
            {
                bool first = offset == 0;
                int chunk = Math.Min(body.Length - offset, first ? firstChunk : nextChunk);
                bool last = offset + chunk == body.Length;
                BitWriter segment = new();
                segment.Write(InteractiveCompositionSegmentType, 8);
                segment.Write(0, 16);
                segment.WriteBytes(descriptors);
                segment.WriteFlag(first);
                segment.WriteFlag(last);
                segment.WriteZeros(6);
                if (first)
                {
                    segment.Write((uint)body.Length, 24); // interactive_composition_length: exact (ig_decode.c:278-283)
                }

                segment.WriteBytes(body.AsSpan(offset, chunk));
                segment.PatchUInt16(1, (ushort)(segment.Length - 3));
                fragments.Add(segment.ToArray());
                offset += chunk;
            }
            while (offset < body.Length);

            return fragments;
        }

        /// <summary>Writes a PDS holding every defined entry of <paramref name="palette"/> in id order.</summary>
        public static byte[] WritePds(Palette palette)
        {
            ArgumentNullException.ThrowIfNull(palette);
            BitWriter writer = new();
            writer.Write(PaletteSegmentType, 8);
            writer.Write(0, 16);
            writer.Write(palette.Id, 8);
            writer.Write(palette.Version, 8);
            foreach (KeyValuePair<byte, PaletteEntry> entry in palette.Entries.OrderBy(e => e.Key))
            {
                writer.Write(entry.Key, 8);
                writer.Write(entry.Value.Y, 8);
                writer.Write(entry.Value.Cr, 8);
                writer.Write(entry.Value.Cb, 8);
                writer.Write(entry.Value.T, 8);
            }

            writer.PatchUInt16(1, (ushort)(writer.Length - 3));
            return writer.ToArray();
        }

        /// <summary>Writes the ODS fragments of <paramref name="graphicsObject"/>.</summary>
        public static IReadOnlyList<byte[]> WriteOds(IgObject graphicsObject)
        {
            ArgumentNullException.ThrowIfNull(graphicsObject);
            byte[] rle = RleEncoder.Encode(graphicsObject.Image);

            // object_data_length counts width + height + RLE (pg_decode.c requires an exact match).
            int firstChunk = MaxSegmentPayload - 4 - 3 - 4;
            int nextChunk = MaxSegmentPayload - 4;
            List<byte[]> fragments = [];
            int offset = 0;
            do
            {
                bool first = offset == 0;
                int chunk = Math.Min(rle.Length - offset, first ? firstChunk : nextChunk);
                bool last = offset + chunk == rle.Length;
                BitWriter segment = new();
                segment.Write(ObjectSegmentType, 8);
                segment.Write(0, 16);
                segment.Write(graphicsObject.Id, 16);
                segment.Write(graphicsObject.Version, 8);
                segment.WriteFlag(first);
                segment.WriteFlag(last);
                segment.WriteZeros(6);
                if (first)
                {
                    segment.Write((uint)(rle.Length + 4), 24);
                    segment.Write((uint)graphicsObject.Image.Width, 16);
                    segment.Write((uint)graphicsObject.Image.Height, 16);
                }

                segment.WriteBytes(rle.AsSpan(offset, chunk));
                segment.PatchUInt16(1, (ushort)(segment.Length - 3));
                fragments.Add(segment.ToArray());
                offset += chunk;
            }
            while (offset < rle.Length);

            return fragments;
        }

        /// <summary>Writes the END segment that completes a display set.</summary>
        public static byte[] WriteEnd() => [EndSegmentType, 0, 0];

        private static byte[] WriteInteractiveCompositionBody(InteractiveComposition composition)
        {
            BitWriter writer = new();
            writer.WriteFlag(false); // stream_model 0: multiplexed with the AV stream
            writer.Write((uint)composition.UiModel, 1);
            writer.WriteZeros(6);
            writer.WriteZeros(7);
            writer.WriteBits(composition.CompositionTimeOutPts, 33);
            writer.WriteZeros(7);
            writer.WriteBits(composition.SelectionTimeOutPts, 33);
            writer.Write(composition.UserTimeOutDuration, 24);
            writer.Write((uint)composition.Pages.Count, 8);
            foreach (IgPage page in composition.Pages)
            {
                writer.Write(page.Id, 8);
                writer.Write(page.Version, 8);
                page.UoMask.WriteTo(writer);
                writer.Write(0, 16); // in_effects: no windows, no effects
                writer.Write(0, 16); // out_effects
                writer.Write(page.AnimationFrameRateCode, 8);
                writer.Write(page.DefaultSelectedButtonId, 16);
                writer.Write(page.DefaultActivatedButtonId, 16);
                writer.Write(page.PaletteId, 8);
                writer.Write((uint)page.BogGroups.Count, 8);
                foreach (ButtonOverlapGroup bog in page.BogGroups)
                {
                    writer.Write(bog.DefaultValidButtonId, 16);
                    writer.Write((uint)bog.Buttons.Count, 8);
                    foreach (IgButton button in bog.Buttons)
                    {
                        WriteButton(writer, button);
                    }
                }
            }

            return writer.ToArray();
        }

        private static void WriteButton(BitWriter writer, IgButton button)
        {
            writer.Write(button.Id, 16);
            writer.Write(button.NumericSelectValue, 16);
            writer.WriteFlag(button.AutoAction);
            writer.WriteZeros(7);
            writer.Write(button.X, 16);
            writer.Write(button.Y, 16);
            writer.Write(button.UpButtonId, 16);
            writer.Write(button.DownButtonId, 16);
            writer.Write(button.LeftButtonId, 16);
            writer.Write(button.RightButtonId, 16);
            writer.Write(button.Normal.StartObjectId, 16);
            writer.Write(button.Normal.EndObjectId, 16);
            writer.WriteFlag(button.Normal.Repeat);
            writer.WriteZeros(7);
            writer.Write(button.SelectedSoundId, 8);
            writer.Write(button.Selected.StartObjectId, 16);
            writer.Write(button.Selected.EndObjectId, 16);
            writer.WriteFlag(button.Selected.Repeat);
            writer.WriteZeros(7);
            writer.Write(button.ActivatedSoundId, 8);
            writer.Write(button.Activated.StartObjectId, 16);
            writer.Write(button.Activated.EndObjectId, 16);
            writer.Write((uint)button.Commands.Count, 16);
            foreach (HdmvCommand command in button.Commands)
            {
                command.WriteTo(writer);
            }
        }
    }
}
