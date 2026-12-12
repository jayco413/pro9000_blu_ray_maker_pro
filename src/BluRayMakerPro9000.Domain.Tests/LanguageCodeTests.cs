using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class LanguageCodeTests
    {
        [Theory]
        [InlineData("eng", "eng")]
        [InlineData("SPA", "spa")]
        [InlineData(" fre ", "fre")]
        public void AcceptsThreeLetterCodesAndLowerCasesThem(string text, string expected)
        {
            Assert.Equal(expected, LanguageCode.Parse(text).Value);
        }

        [Theory]
        [InlineData("en")]
        [InlineData("engl")]
        [InlineData("e1g")]
        [InlineData("")]
        [InlineData(null)]
        public void RejectsAnythingElse(string? text)
        {
            Assert.False(LanguageCode.TryParse(text, out _));
        }

        [Fact]
        public void ParseExplainsTheExpectedForm()
        {
            FormatException exception = Assert.Throws<FormatException>(() => LanguageCode.Parse("english"));
            Assert.Contains("ISO 639-2", exception.Message, StringComparison.Ordinal);
        }
    }
}
