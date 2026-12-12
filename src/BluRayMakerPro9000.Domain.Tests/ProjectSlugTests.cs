using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class ProjectSlugTests
    {
        [Theory]
        [InlineData("sample-disc", true)]
        [InlineData("disc2", true)]
        [InlineData("Sample-Disc", false)]
        [InlineData("early--years", false)]
        [InlineData("-early", false)]
        [InlineData("sample_disc", false)]
        [InlineData("", false)]
        public void MatchesTheDatabaseConstraint(string slug, bool expected)
        {
            Assert.Equal(expected, ProjectSlug.IsValid(slug));
        }

        [Fact]
        public void RequireThrowsWithGuidance()
        {
            FormatException exception = Assert.Throws<FormatException>(() => ProjectSlug.Require("Bad Slug"));
            Assert.Contains("sample-disc", exception.Message, StringComparison.Ordinal);
        }
    }
}
