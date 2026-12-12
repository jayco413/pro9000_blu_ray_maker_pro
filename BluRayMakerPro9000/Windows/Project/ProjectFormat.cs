using System.Globalization;
using System.Text.Json;
using BluRayMakerPro9000.AppSupport.Budget;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>Parsing and formatting of the values the project windows edit (sizes, timecodes, probe results).</summary>
    internal static class ProjectFormat
    {
        private static readonly (string Suffix, long Factor)[] Units =
        [
            ("tib", 1L << 40), ("gib", 1L << 30), ("mib", 1L << 20), ("kib", 1L << 10),
            ("tb", 1_000_000_000_000), ("gb", 1_000_000_000), ("mb", 1_000_000), ("kb", 1_000),
            ("bytes", 1), ("byte", 1), ("b", 1),
        ];

        private static readonly Dictionary<string, AssetKind> KindsByExtension = new(StringComparer.OrdinalIgnoreCase)
        {
            [".mkv"] = AssetKind.Video, [".mp4"] = AssetKind.Video, [".m4v"] = AssetKind.Video, [".mov"] = AssetKind.Video,
            [".avi"] = AssetKind.Video, [".m2ts"] = AssetKind.Video, [".mts"] = AssetKind.Video, [".ts"] = AssetKind.Video,
            [".mpg"] = AssetKind.Video, [".mpeg"] = AssetKind.Video, [".vob"] = AssetKind.Video, [".dv"] = AssetKind.Video,
            [".mxf"] = AssetKind.Video, [".264"] = AssetKind.Video, [".h264"] = AssetKind.Video, [".webm"] = AssetKind.Video,
            [".wav"] = AssetKind.Audio, [".flac"] = AssetKind.Audio, [".ac3"] = AssetKind.Audio, [".eac3"] = AssetKind.Audio,
            [".dts"] = AssetKind.Audio, [".mp3"] = AssetKind.Audio, [".aac"] = AssetKind.Audio, [".m4a"] = AssetKind.Audio,
            [".aif"] = AssetKind.Audio, [".aiff"] = AssetKind.Audio, [".w64"] = AssetKind.Audio,
            [".srt"] = AssetKind.Subtitle, [".sup"] = AssetKind.Subtitle, [".ass"] = AssetKind.Subtitle, [".ssa"] = AssetKind.Subtitle,
            [".vtt"] = AssetKind.Subtitle, [".idx"] = AssetKind.Subtitle, [".sub"] = AssetKind.Subtitle,
            [".png"] = AssetKind.Image, [".jpg"] = AssetKind.Image, [".jpeg"] = AssetKind.Image, [".bmp"] = AssetKind.Image,
            [".tif"] = AssetKind.Image, [".tiff"] = AssetKind.Image, [".gif"] = AssetKind.Image, [".webp"] = AssetKind.Image,
            [".ttf"] = AssetKind.Font, [".otf"] = AssetKind.Font, [".woff"] = AssetKind.Font, [".woff2"] = AssetKind.Font,
            [".pdf"] = AssetKind.Document, [".txt"] = AssetKind.Document, [".md"] = AssetKind.Document, [".docx"] = AssetKind.Document,
        };

        /// <summary>
        /// Parses a size: whole bytes (separators <c>,</c>, <c>_</c> and spaces allowed) or a number with a unit
        /// (<c>KB MB GB TB</c> decimal, <c>KiB MiB GiB TiB</c> binary).
        /// </summary>
        public static bool TryParseBytes(string? text, out long bytes)
        {
            bytes = 0;
            string value = (text ?? string.Empty).Trim().Replace(",", string.Empty, StringComparison.Ordinal).Replace("_", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
            if (value.Length == 0)
            {
                return false;
            }

            long factor = 1;
            foreach ((string suffix, long unit) in Units)
            {
                if (value.EndsWith(suffix, StringComparison.Ordinal))
                {
                    factor = unit;
                    value = value[..^suffix.Length];
                    break;
                }
            }

            value = value.Replace(" ", string.Empty, StringComparison.Ordinal);
            if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number))
            {
                return false;
            }

            decimal result = decimal.Round(number * factor, 0, MidpointRounding.AwayFromZero);
            if (result > long.MaxValue)
            {
                return false;
            }

            bytes = (long)result;
            return true;
        }

        /// <summary>Formats whole bytes for editing, with thousands separators (round-trips through <see cref="TryParseBytes"/>).</summary>
        public static string FormatBytesForEditing(long bytes) => bytes.ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>A short readable size, for example <c>25.03 GB</c>, or an empty string when unknown.</summary>
        public static string FormatSize(long? bytes) => bytes is long value ? DiscSizeFormatter.FormatGigabytes(value) : string.Empty;

        /// <summary>Guesses an asset's kind from its file extension; <see cref="AssetKind.Other"/> when unknown.</summary>
        public static AssetKind GuessAssetKind(string path)
        {
            return KindsByExtension.TryGetValue(Path.GetExtension(path ?? string.Empty), out AssetKind kind) ? kind : AssetKind.Other;
        }

        /// <summary>Parses an optional timecode: empty text is <c>null</c>.</summary>
        /// <returns>False with an error message when the text is not a timecode.</returns>
        public static bool TryParseOptionalTimecode(string? text, out Timecode? value, out string? error)
        {
            value = null;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                return true;
            }

            if (Timecode.TryParse(text.Trim(), null, out Timecode parsed, out error))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        /// <summary>Formats an optional timecode as <c>hh:mm:ss.fff</c>, or an empty string.</summary>
        public static string FormatTimecode(Timecode? value) => value?.ToString() ?? string.Empty;

        /// <summary>
        /// Summarizes an ffprobe result for a listing, for example <c>h264 1920x1080, ac3 6ch, 01:23:45</c>; an empty
        /// string when there is no probe or it cannot be read.
        /// </summary>
        public static string DescribeProbe(string? probeJson)
        {
            if (string.IsNullOrWhiteSpace(probeJson))
            {
                return string.Empty;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(probeJson);
                JsonElement root = document.RootElement;
                List<string> parts = [];
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("streams", out JsonElement streams) && streams.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement stream in streams.EnumerateArray())
                    {
                        string codec = Text(stream, "codec_name") ?? "?";
                        switch (Text(stream, "codec_type"))
                        {
                            case "video" when Number(stream, "width") is double width && Number(stream, "height") is double height:
                                parts.Add(string.Create(CultureInfo.InvariantCulture, $"{codec} {width:0}x{height:0}"));
                                break;
                            case "video":
                                parts.Add(codec);
                                break;
                            case "audio":
                                parts.Add(Number(stream, "channels") is double channels ? string.Create(CultureInfo.InvariantCulture, $"{codec} {channels:0}ch") : codec);
                                break;
                            case "subtitle":
                                parts.Add($"{codec} subtitles");
                                break;
                        }
                    }
                }

                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("format", out JsonElement format) && Number(format, "duration") is double seconds && seconds >= 0)
                {
                    parts.Add(Timecode.FromMilliseconds((long)Math.Round(seconds * 1000)).ToString());
                }

                return string.Join(", ", parts);
            }
            catch (JsonException)
            {
                return string.Empty;
            }
        }

        private static string? Text(JsonElement element, string name)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }

        private static double? Number(JsonElement element, string name)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out JsonElement value))
            {
                return null;
            }

            return value.ValueKind switch
            {
                JsonValueKind.Number => value.GetDouble(),
                JsonValueKind.String when double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) => parsed,
                _ => null,
            };
        }
    }
}
