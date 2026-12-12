using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.AppSupport.Tests
{
    public class ProjectServiceResolutionTests
    {
        private static readonly Guid ProjectId = Guid.NewGuid();

        private static ProjectSnapshot Snapshot() => new()
        {
            Project = new Project { ProjectId = ProjectId, Slug = "sample-disc", DisplayName = "x", DiscTitle = "x" },
            Titles =
            [
                new Title { TitleId = Guid.NewGuid(), ProjectId = ProjectId, TitleKind = TitleKind.Feature, DisplayName = "Harbor Lights", ProductionNumber = "01", SortOrder = 1 },
                new Title { TitleId = Guid.NewGuid(), ProjectId = ProjectId, TitleKind = TitleKind.Feature, DisplayName = "The Lighthouse", ProductionNumber = "02", SortOrder = 2 },
                new Title { TitleId = Guid.NewGuid(), ProjectId = ProjectId, TitleKind = TitleKind.Trailer, DisplayName = "Trailer", SortOrder = 3 },
                new Title { TitleId = Guid.NewGuid(), ProjectId = ProjectId, TitleKind = TitleKind.Trailer, DisplayName = "trailer", SortOrder = 4 },
            ],
            Assets = [new Asset { AssetId = Guid.NewGuid(), ProjectId = ProjectId, AssetKind = AssetKind.Video, DisplayName = "final harbor lights.dv", SourcePath = "S:/Shared/final harbor lights.dv" }],
        };

        [Theory]
        [InlineData("01", "Harbor Lights")]
        [InlineData("the lighthouse", "The Lighthouse")]
        public void TitlesResolveByProductionNumberOrName(string reference, string expected)
        {
            Assert.Equal(expected, StudioProjectService.ResolveTitle(Snapshot(), reference).DisplayName);
        }

        [Fact]
        public void TitlesResolveById()
        {
            ProjectSnapshot snapshot = Snapshot();

            Assert.Same(snapshot.Titles[1], StudioProjectService.ResolveTitle(snapshot, snapshot.Titles[1].TitleId.ToString()));
        }

        [Fact]
        public void UnknownAndAmbiguousTitlesAreExplained()
        {
            Assert.Contains("has no title", Assert.Throws<StudioCommandException>(() => StudioProjectService.ResolveTitle(Snapshot(), "05")).Message, StringComparison.Ordinal);
            Assert.Contains("matches 2 titles", Assert.Throws<StudioCommandException>(() => StudioProjectService.ResolveTitle(Snapshot(), "Trailer")).Message, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("S:\\Shared\\final harbor lights.dv")]
        [InlineData("final harbor lights.dv")]
        public void AssetsResolveByPathOrName(string reference)
        {
            Assert.Equal("final harbor lights.dv", StudioProjectService.ResolveAsset(Snapshot(), reference).DisplayName);
        }
    }
}
