using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class TimecodeTests
    {
        [Fact]
        public void MillisecondsRoundTripExactlyThrough90kHzTicks()
        {
            Timecode value = Timecode.FromMilliseconds(4_745_123);

            Assert.Equal(4_745_123L * 90, value.Ticks90k);
            Assert.Equal(4_745_123, value.TotalMilliseconds);
            Assert.Equal(4_745_123L * 45, value.Ticks45k);
        }

        [Theory]
        [InlineData("01:19:05.123", 4_745_123)]
        [InlineData("00:00:00", 0)]
        [InlineData("12:34.5", 754_500)]
        [InlineData("90", 90_000)]
        [InlineData(" 00:00:01.000 ", 1000)]
        public void ParsesMillisecondForms(string text, long expectedMilliseconds)
        {
            Assert.Equal(expectedMilliseconds, Timecode.Parse(text).TotalMilliseconds);
        }

        [Theory]
        [InlineData("")]
        [InlineData("aa:bb:cc")]
        [InlineData("00:61:00")]
        [InlineData("00:00:60")]
        [InlineData("00:00:01.0005")]
        [InlineData("-1")]
        [InlineData("1:2:3:4:5")]
        public void RejectsInvalidText(string text)
        {
            Assert.False(Timecode.TryParse(text, null, out _, out string? error));
            Assert.False(string.IsNullOrEmpty(error));
        }

        [Fact]
        public void FrameFormNeedsAFrameRate()
        {
            Assert.False(Timecode.TryParse("00:00:01:12", null, out _, out string? error));
            Assert.Contains("frame rate", error, StringComparison.Ordinal);
        }

        [Fact]
        public void FrameFormAt23976CountsNominal24FramesPerSecond()
        {
            Timecode value = Timecode.Parse("00:00:01:00", FrameRate.Film23976);

            // Frame 24 at 24000/1001 starts at 1.001 s = 90090 ticks.
            Assert.Equal(90_090, value.Ticks90k);
            Assert.Equal(24, value.ToFrames(FrameRate.Film23976));
        }

        [Fact]
        public void FrameNumberOutsideTheNominalRateIsRejected()
        {
            Assert.False(Timecode.TryParse("00:00:01:24", FrameRate.Film23976, out _, out _));
        }

        [Fact]
        public void FramesAt23976AreExactEveryFourthFrame()
        {
            Assert.Equal(15_015, Timecode.FromFrames(4, FrameRate.Film23976).Ticks90k);
            Assert.Equal(3_754, Timecode.FromFrames(1, FrameRate.Film23976).Ticks90k);
        }

        [Fact]
        public void FormatsAsHoursMinutesSecondsMilliseconds()
        {
            Assert.Equal("01:19:05.123", Timecode.FromMilliseconds(4_745_123).ToString());
            Assert.Equal("00:00:00.000", Timecode.Zero.ToString());
        }

        [Fact]
        public void NegativeValuesAreRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Timecode(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Timecode.FromMilliseconds(1) - Timecode.FromMilliseconds(2));
        }

        [Fact]
        public void ComparesByPosition()
        {
            Timecode early = Timecode.FromMilliseconds(10);
            Timecode late = Timecode.FromMilliseconds(20);

            Assert.True(early < late);
            Assert.True(late >= early);
            Assert.Equal(Timecode.FromMilliseconds(30), early + late);
            Assert.Equal(-1, early.CompareTo(late));
        }
    }
}
