namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// Encodes a validated display set into timed segments in decoding order ICS, PDS..., ODS..., END
    /// (libbluray drops PDS/ODS/END that arrive before an ICS; interactive-graphics.md section 1).
    /// </summary>
    /// <remarks>
    /// Timing (interactive-graphics.md section 7, PG practice; IG specifics UNVERIFIED): the ICS PTS is the
    /// presentation time; its DTS is earlier by the plane composition time plus every object's decode time. PDS
    /// have PTS = DTS = ICS DTS. Objects decode back to back from the ICS DTS (ODS PTS = DTS + decode time). END
    /// has PTS = DTS = the last ODS PTS. Fragments of one ICS/ODS share its timestamps.
    /// </remarks>
    public static class IgDisplaySetEncoder
    {
        /// <summary>Encodes <paramref name="displaySet"/> so the menu is presented at <paramref name="presentationTime"/>.</summary>
        /// <param name="displaySet">The display set.</param>
        /// <param name="presentationTime">ICS PTS in 90 kHz (normally the first video PTS of the clip).</param>
        /// <param name="model">Decoder rate assumptions.</param>
        /// <exception cref="ArgumentException">The display set fails validation, or the timeline would start before 0.</exception>
        public static IReadOnlyList<GraphicsSegment> Encode(IgDisplaySet displaySet, long presentationTime, IgDecoderModel model)
        {
            ArgumentNullException.ThrowIfNull(displaySet);
            ArgumentNullException.ThrowIfNull(model);
            IReadOnlyList<string> errors = IgCompositionValidator.Validate(displaySet);
            if (errors.Count > 0)
            {
                throw new ArgumentException("Invalid IG display set: " + string.Join(" ", errors), nameof(displaySet));
            }

            InteractiveComposition composition = displaySet.Composition;
            long decodedBytes = displaySet.Objects.Sum(o => (long)o.Image.Width * o.Image.Height);
            if (decodedBytes > IgDecoderModel.ObjectBufferBytes)
            {
                throw new ArgumentException($"The display set decodes to {decodedBytes} bytes of objects; the object buffer budget is {IgDecoderModel.ObjectBufferBytes}.", nameof(displaySet));
            }

            long decodeTotal = displaySet.Objects.Sum(o => model.ObjectDecodeTicks(o.Image.Width, o.Image.Height));
            long icsDts = presentationTime - model.PlaneCompositionTicks(composition.Width, composition.Height) - decodeTotal;
            if (icsDts < 0)
            {
                throw new ArgumentException($"Presentation time {presentationTime} is too early: decoding needs to start at {icsDts}.");
            }

            List<GraphicsSegment> segments = [];
            foreach (byte[] fragment in IgSegmentWriter.WriteIcs(composition))
            {
                segments.Add(new GraphicsSegment(fragment, icsDts, presentationTime));
            }

            foreach (Palette palette in displaySet.Palettes)
            {
                segments.Add(new GraphicsSegment(IgSegmentWriter.WritePds(palette), icsDts, icsDts));
            }

            long decodeTime = icsDts;
            foreach (IgObject graphicsObject in displaySet.Objects)
            {
                long end = decodeTime + model.ObjectDecodeTicks(graphicsObject.Image.Width, graphicsObject.Image.Height);
                foreach (byte[] fragment in IgSegmentWriter.WriteOds(graphicsObject))
                {
                    segments.Add(new GraphicsSegment(fragment, decodeTime, end));
                }

                decodeTime = end;
            }

            segments.Add(new GraphicsSegment(IgSegmentWriter.WriteEnd(), decodeTime, decodeTime));

            long codedBytes = segments.Sum(s => (long)s.Bytes.Length);
            if (codedBytes > IgDecoderModel.CodedDataBufferBytes)
            {
                throw new ArgumentException($"The display set is {codedBytes} bytes coded; it must fit the {IgDecoderModel.CodedDataBufferBytes}-byte coded data buffer.", nameof(displaySet));
            }

            if (presentationTime - icsDts > IgDecoderModel.MaxDecodeLeadTicks)
            {
                throw new ArgumentException($"Decoding needs {presentationTime - icsDts} ticks before presentation; at most {IgDecoderModel.MaxDecodeLeadTicks} are allowed.", nameof(displaySet));
            }

            return segments;
        }

        /// <summary>The time from the ICS DTS to its PTS for <paramref name="displaySet"/> (the decode lead the mux must allow).</summary>
        public static long DecodeLead(IgDisplaySet displaySet, IgDecoderModel model)
        {
            ArgumentNullException.ThrowIfNull(displaySet);
            ArgumentNullException.ThrowIfNull(model);
            return model.PlaneCompositionTicks(displaySet.Composition.Width, displaySet.Composition.Height)
                + displaySet.Objects.Sum(o => model.ObjectDecodeTicks(o.Image.Width, o.Image.Height));
        }
    }
}
