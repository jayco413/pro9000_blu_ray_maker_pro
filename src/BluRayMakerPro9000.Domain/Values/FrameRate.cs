using System.Globalization;

namespace BluRayMakerPro9000.Domain.Values
{
    /// <summary>
    /// A video frame rate as an exact rational number (for example 24000/1001 for 23.976 fps).
    /// </summary>
    public readonly record struct FrameRate
    {
        /// <summary>Creates a frame rate of <paramref name="numerator"/>/<paramref name="denominator"/> frames per second.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Either part is not positive.</exception>
        public FrameRate(int numerator, int denominator)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numerator);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);
            Numerator = numerator;
            Denominator = denominator;
        }

        /// <summary>23.976 fps (24000/1001), the Blu-ray film rate.</summary>
        public static FrameRate Film23976 => new(24000, 1001);

        /// <summary>24 fps.</summary>
        public static FrameRate Film24 => new(24, 1);

        /// <summary>25 fps (PAL).</summary>
        public static FrameRate Pal25 => new(25, 1);

        /// <summary>29.97 fps (30000/1001, NTSC).</summary>
        public static FrameRate Ntsc2997 => new(30000, 1001);

        /// <summary>50 fps.</summary>
        public static FrameRate Pal50 => new(50, 1);

        /// <summary>59.94 fps (60000/1001).</summary>
        public static FrameRate Ntsc5994 => new(60000, 1001);

        /// <summary>Gets the numerator (frames).</summary>
        public int Numerator { get; }

        /// <summary>Gets the denominator (seconds).</summary>
        public int Denominator { get; }

        /// <summary>Gets the rate as a floating-point number, for display only.</summary>
        public double FramesPerSecond => (double)Numerator / Denominator;

        /// <inheritdoc />
        public override string ToString()
        {
            return string.Create(CultureInfo.InvariantCulture, $"{Numerator}/{Denominator}");
        }
    }
}
