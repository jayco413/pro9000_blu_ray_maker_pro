using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Encodes <see cref="StreamAttributes"/> in the two on-disc forms: the 6-byte MPLS stream_attributes() and the
    /// 22-byte CLPI StreamCodingInfo; decodes the CLPI form.
    /// </summary>
    internal static class StreamAttributesCodec
    {
        // tsMuxeR writes the ISRC as ASCII zeros ("00" "000" "00" "00000"; tsPacket.cpp:499-505). libbluray only
        // copies these bytes (bdmv-file-formats.md section 4.4).
        private const string EmptyIsrc = "000000000000";

        /// <summary>Writes the MPLS form: length 5, coding type, 4 attribute bytes (LB mpls_parse.c:154-209).</summary>
        public static void WriteStnAttributes(BitWriter writer, StreamAttributes attributes)
        {
            writer.Write(5, 8);
            writer.Write((uint)attributes.CodingType, 8);
            if (attributes.IsVideo)
            {
                writer.Write((uint)attributes.VideoFormat, 4);
                writer.Write((uint)attributes.FrameRate, 4);
                writer.WriteZeros(24);
            }
            else if (attributes.IsAudio)
            {
                writer.Write((uint)attributes.AudioPresentation, 4);
                writer.Write((uint)attributes.SamplingFrequency, 4);
                writer.WriteAscii(RequireLanguage(attributes.Language), 3);
            }
            else if (attributes.IsGraphics)
            {
                writer.WriteAscii(RequireLanguage(attributes.Language), 3);
                writer.WriteZeros(8);
            }
            else
            {
                throw new NotSupportedException($"Coding type {attributes.CodingType} is not supported in an STN table.");
            }
        }

        /// <summary>Writes the CLPI form: length 21 + 21 bytes (LB clpi_parse.c:44-123; TSM tsPacket.cpp:546-599).</summary>
        public static void WriteClipCodingInfo(BitWriter writer, StreamAttributes attributes)
        {
            writer.Write(0x15, 8);
            writer.Write((uint)attributes.CodingType, 8);
            if (attributes.IsVideo)
            {
                writer.Write((uint)attributes.VideoFormat, 4);
                writer.Write((uint)attributes.FrameRate, 4);
                writer.Write((uint)attributes.AspectRatio, 4);
                writer.WriteZeros(2);
                writer.WriteFlag(false); // cc_flag
                writer.WriteZeros(17);
            }
            else if (attributes.IsAudio)
            {
                writer.Write((uint)attributes.AudioPresentation, 4);
                writer.Write((uint)attributes.SamplingFrequency, 4);
                writer.WriteAscii(RequireLanguage(attributes.Language), 3);
            }
            else if (attributes.IsGraphics)
            {
                writer.WriteAscii(RequireLanguage(attributes.Language), 3);
                writer.WriteZeros(8);
            }
            else
            {
                throw new NotSupportedException($"Coding type {attributes.CodingType} is not supported in a CLPI.");
            }

            writer.WriteAscii(EmptyIsrc, 12);
            writer.WriteZeros(32);
        }

        /// <summary>Reads the CLPI form written by <see cref="WriteClipCodingInfo"/> (or by tsMuxeR).</summary>
        public static StreamAttributes ReadClipCodingInfo(BitReader reader)
        {
            int length = (int)reader.Read(8);
            int start = reader.BytePosition;
            StreamCodingType codingType = (StreamCodingType)reader.Read(8);
            StreamAttributes result;
            switch ((int)codingType)
            {
                case 0x01 or 0x02 or 0x1B or 0xEA or 0x20 or 0x24:
                    VideoFormat format = (VideoFormat)reader.Read(4);
                    FrameRate rate = (FrameRate)reader.Read(4);
                    AspectRatio aspect = (AspectRatio)reader.Read(4);
                    reader.Skip(2);
                    reader.ReadFlag();
                    result = new StreamAttributes(codingType, format, rate, aspect);
                    break;
                case >= 0x80 and <= 0x86 or 0xA1 or 0xA2:
                    AudioPresentationType presentation = (AudioPresentationType)reader.Read(4);
                    SamplingFrequency frequency = (SamplingFrequency)reader.Read(4);
                    result = new StreamAttributes(
                        codingType, AudioPresentation: presentation, SamplingFrequency: frequency,
                        Language: reader.ReadAscii(3));
                    break;
                case 0x90 or 0x91:
                    result = new StreamAttributes(codingType, Language: reader.ReadAscii(3));
                    reader.Skip(8);
                    break;
                default:
                    result = new StreamAttributes(codingType);
                    break;
            }

            reader.SeekByte(start + length);
            return result;
        }

        private static string RequireLanguage(string language)
        {
            if (language is not { Length: 3 })
            {
                throw new ArgumentException($"Language codes are 3-letter ISO 639-2 codes, got '{language}'.", nameof(language));
            }

            return language;
        }
    }
}
