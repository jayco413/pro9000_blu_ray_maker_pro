using System.Globalization;

namespace BluRayMakerPro9000.Domain.Values
{
    /// <summary>
    /// A non-negative position or duration on a title's program timeline, held exactly in 90 kHz ticks (the MPEG
    /// presentation clock). The database stores milliseconds; Blu-ray playlists use 45 kHz ticks.
    /// </summary>
    public readonly record struct Timecode : IComparable<Timecode>
    {
        /// <summary>Ticks per second of the 90 kHz presentation clock.</summary>
        public const long TicksPerSecond = 90_000;

        /// <summary>Ticks per millisecond of the 90 kHz presentation clock.</summary>
        public const long TicksPerMillisecond = 90;

        /// <summary>Creates a timecode from 90 kHz ticks.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
        public Timecode(long ticks90k)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(ticks90k);
            Ticks90k = ticks90k;
        }

        /// <summary>Gets the zero timecode.</summary>
        public static Timecode Zero => default;

        /// <summary>Gets the value in 90 kHz ticks.</summary>
        public long Ticks90k { get; }

        /// <summary>Gets the value in 45 kHz ticks (Blu-ray playlist time base), rounded down.</summary>
        public long Ticks45k => Ticks90k / 2;

        /// <summary>Gets the value in whole milliseconds, rounded down.</summary>
        public long TotalMilliseconds => Ticks90k / TicksPerMillisecond;

        /// <summary>Creates a timecode from milliseconds (exact).</summary>
        public static Timecode FromMilliseconds(long milliseconds)
        {
            return new Timecode(checked(milliseconds * TicksPerMillisecond));
        }

        /// <summary>Creates a timecode from 45 kHz ticks (exact).</summary>
        public static Timecode FromTicks45k(long ticks45k)
        {
            return new Timecode(checked(ticks45k * 2));
        }

        /// <summary>
        /// Creates the timecode at which frame <paramref name="frames"/> starts, rounded to the nearest 90 kHz tick
        /// (23.976 fps frames are 3753.75 ticks long, so exactness holds only every fourth frame).
        /// </summary>
        public static Timecode FromFrames(long frames, FrameRate rate)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(frames);
            long scaled = checked(frames * TicksPerSecond * rate.Denominator);
            return new Timecode((scaled + (rate.Numerator / 2)) / rate.Numerator);
        }

        /// <summary>Gets the index of the frame that contains this position.</summary>
        public long ToFrames(FrameRate rate)
        {
            return checked(Ticks90k * rate.Numerator) / (TicksPerSecond * rate.Denominator);
        }

        /// <summary>
        /// Parses <c>[[hh:]mm:]ss[.fff]</c> (milliseconds), or <c>hh:mm:ss:ff</c> (non-drop frames) when
        /// <paramref name="frameRate"/> is given.
        /// </summary>
        /// <exception cref="FormatException">The text is not a timecode.</exception>
        public static Timecode Parse(string text, FrameRate? frameRate = null)
        {
            if (TryParse(text, frameRate, out Timecode value, out string? error))
            {
                return value;
            }

            throw new FormatException(error);
        }

        /// <summary>Tries to parse a timecode; see <see cref="Parse"/>.</summary>
        public static bool TryParse(string? text, FrameRate? frameRate, out Timecode value, out string? error)
        {
            value = Zero;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "A timecode is required (hh:mm:ss.fff).";
                return false;
            }

            string[] parts = text.Trim().Split(':');
            if (parts.Length == 4)
            {
                return TryParseFrames(text, parts, frameRate, out value, out error);
            }

            if (parts.Length > 3)
            {
                error = $"'{text}' is not a timecode (hh:mm:ss.fff).";
                return false;
            }

            long hours = 0;
            long minutes = 0;
            int secondsIndex = parts.Length - 1;
            if (parts.Length == 3 && !TryParseWhole(parts[0], out hours))
            {
                error = $"'{text}' has an invalid hours field.";
                return false;
            }

            if (parts.Length >= 2 && (!TryParseWhole(parts[secondsIndex - 1], out minutes) || (parts.Length == 3 && minutes > 59)))
            {
                error = $"'{text}' has an invalid minutes field.";
                return false;
            }

            if (!decimal.TryParse(parts[secondsIndex], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal seconds)
                || (parts.Length >= 2 && seconds >= 60m))
            {
                error = $"'{text}' has an invalid seconds field.";
                return false;
            }

            decimal milliseconds = seconds * 1000m;
            if (milliseconds != decimal.Truncate(milliseconds))
            {
                error = $"'{text}' is finer than one millisecond.";
                return false;
            }

            value = FromMilliseconds(checked((((hours * 60) + minutes) * 60_000) + (long)milliseconds));
            return true;
        }

        /// <summary>Formats as <c>hh:mm:ss.fff</c> (milliseconds rounded down).</summary>
        public override string ToString()
        {
            long ms = TotalMilliseconds;
            return string.Create(
                CultureInfo.InvariantCulture,
                $"{ms / 3_600_000:00}:{ms / 60_000 % 60:00}:{ms / 1000 % 60:00}.{ms % 1000:000}");
        }

        /// <inheritdoc />
        public int CompareTo(Timecode other)
        {
            return Ticks90k.CompareTo(other.Ticks90k);
        }

        /// <summary>Adds two timecodes.</summary>
        public static Timecode operator +(Timecode left, Timecode right)
        {
            return new Timecode(checked(left.Ticks90k + right.Ticks90k));
        }

        /// <summary>Subtracts two timecodes; the result must not be negative.</summary>
        public static Timecode operator -(Timecode left, Timecode right)
        {
            return new Timecode(left.Ticks90k - right.Ticks90k);
        }

        /// <summary>Compares two timecodes.</summary>
        public static bool operator <(Timecode left, Timecode right)
        {
            return left.Ticks90k < right.Ticks90k;
        }

        /// <summary>Compares two timecodes.</summary>
        public static bool operator >(Timecode left, Timecode right)
        {
            return left.Ticks90k > right.Ticks90k;
        }

        /// <summary>Compares two timecodes.</summary>
        public static bool operator <=(Timecode left, Timecode right)
        {
            return left.Ticks90k <= right.Ticks90k;
        }

        /// <summary>Compares two timecodes.</summary>
        public static bool operator >=(Timecode left, Timecode right)
        {
            return left.Ticks90k >= right.Ticks90k;
        }

        private static bool TryParseFrames(string text, string[] parts, FrameRate? frameRate, out Timecode value, out string? error)
        {
            value = Zero;
            error = null;
            if (frameRate is not FrameRate rate)
            {
                error = $"'{text}' uses frames (hh:mm:ss:ff); a frame rate is needed to read it.";
                return false;
            }

            if (!TryParseWhole(parts[0], out long hours)
                || !TryParseWhole(parts[1], out long minutes) || minutes > 59
                || !TryParseWhole(parts[2], out long seconds) || seconds > 59
                || !TryParseWhole(parts[3], out long frames)
                || frames >= (rate.Numerator + rate.Denominator - 1) / rate.Denominator)
            {
                error = $"'{text}' is not a valid hh:mm:ss:ff timecode at {rate} fps.";
                return false;
            }

            // Non-drop-frame counting: the nominal (rounded-up) rate names the frames within each second.
            long nominal = (rate.Numerator + rate.Denominator - 1) / rate.Denominator;
            long totalFrames = checked((((hours * 60) + minutes) * 60 + seconds) * nominal + frames);
            value = FromFrames(totalFrames, rate);
            return true;
        }

        private static bool TryParseWhole(string text, out long value)
        {
            return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }
}
