using BluRayMakerPro9000.AppSupport.Budget;

namespace BluRayMakerPro9000.AppSupport.Tests.Budget
{
    /// <summary>Human-readable disc sizes.</summary>
    public sealed class DiscSizeFormatterTests
    {
        [Theory]
        [InlineData(23_948_623_872, "23.95 GB")]
        [InlineData(25_025_314_816, "25.03 GB")]
        [InlineData(0, "0.00 GB")]
        [InlineData(4_999_999, "0.00 GB")]
        [InlineData(5_000_000, "0.01 GB")]
        [InlineData(-750_759_444, "-0.75 GB")]
        public void FormatsDecimalGigabytesWithTwoDecimals(long bytes, string expected)
        {
            Assert.Equal(expected, DiscSizeFormatter.FormatGigabytes(bytes));
        }

        [Theory]
        [InlineData(23_948_623_872, "23,948,623,872 bytes")]
        [InlineData(1, "1 byte")]
        [InlineData(0, "0 bytes")]
        [InlineData(-1_000, "-1,000 bytes")]
        public void FormatsExactBytes(long bytes, string expected)
        {
            Assert.Equal(expected, DiscSizeFormatter.FormatBytes(bytes));
        }

        [Fact]
        public void FormatsBoth()
        {
            Assert.Equal("23.95 GB (23,948,623,872 bytes)", DiscSizeFormatter.Format(23_948_623_872));
        }
    }
}
