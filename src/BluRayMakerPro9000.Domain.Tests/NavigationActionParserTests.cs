using BluRayMakerPro9000.Domain.Navigation;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class NavigationActionParserTests
    {
        [Fact]
        public void ParsesPlayChapter()
        {
            Guid title = Guid.NewGuid();

            Assert.True(NavigationActionParser.TryParse($"{{\"kind\":\"play_chapter\",\"title\":\"{title}\",\"chapter\":3}}", out NavigationAction? action, out _));
            Assert.Equal(NavigationActionKind.PlayChapter, action!.Kind);
            Assert.Equal(title, action.TitleId);
            Assert.Equal(3, action.ChapterNumber);
        }

        [Fact]
        public void ParsesSubtitleOff()
        {
            Assert.True(NavigationActionParser.TryParse("{\"kind\":\"set_subtitle\",\"stream\":\"off\"}", out NavigationAction? action, out _));
            Assert.True(action!.IsSubtitleOff);
        }

        [Theory]
        [InlineData("{\"kind\":\"return_to_menu\"}")]
        [InlineData("{\"kind\":\"resume\"}")]
        [InlineData("{\"kind\":\"set_audio\",\"stream\":2}")]
        public void ParsesActionsWithoutReferences(string json)
        {
            Assert.True(NavigationActionParser.TryParse(json, out _, out string? error), error);
        }

        [Theory]
        [InlineData("", "empty")]
        [InlineData("[1]", "kind")]
        [InlineData("{\"kind\":\"explode\"}", "unknown action kind")]
        [InlineData("{\"kind\":\"play_title\"}", "needs 'title'")]
        [InlineData("{\"kind\":\"go_page\",\"menu\":\"5c4a5d0e-0000-0000-0000-000000000000\"}", "needs 'menu'")]
        [InlineData("{not json", "not valid JSON")]
        public void ExplainsInvalidActions(string json, string expected)
        {
            Assert.False(NavigationActionParser.TryParse(json, out _, out string? error));
            Assert.Contains(expected, error, StringComparison.Ordinal);
        }
    }
}
