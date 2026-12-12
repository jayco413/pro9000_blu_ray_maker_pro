using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;
using BluRayMakerPro9000.Windows.ProjectWindows;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>Parsing and formatting used by the project explorer.</summary>
    public sealed class ProjectFormatTests
    {
        [Theory]
        [InlineData("25025314816", 25_025_314_816)]
        [InlineData("25,025,314,816", 25_025_314_816)]
        [InlineData(" 50 GB ", 50_000_000_000)]
        [InlineData("1 GiB", 1_073_741_824)]
        [InlineData("500MB", 500_000_000)]
        [InlineData("1.5 MiB", 1_572_864)]
        [InlineData("0", 0)]
        [InlineData("12 bytes", 12)]
        public void SizesParseFromBytesOrUnits(string text, long expected)
        {
            Assert.True(ProjectFormat.TryParseBytes(text, out long bytes));
            Assert.Equal(expected, bytes);
        }

        [Theory]
        [InlineData("")]
        [InlineData("big")]
        [InlineData("-5")]
        [InlineData("5 parsecs")]
        public void NonSizesAreRejected(string text)
        {
            Assert.False(ProjectFormat.TryParseBytes(text, out _));
        }

        [Fact]
        public void EditedSizesRoundTrip()
        {
            string text = ProjectFormat.FormatBytesForEditing(DomainLimits.Bd25CapacityBytes);
            Assert.Equal("25,025,314,816", text);
            Assert.True(ProjectFormat.TryParseBytes(text, out long back));
            Assert.Equal(DomainLimits.Bd25CapacityBytes, back);
        }

        [Theory]
        [InlineData(@"T:\Archive\Harbor Lights\harbor.MKV", AssetKind.Video)]
        [InlineData("/media/a/menu.png", AssetKind.Image)]
        [InlineData("music.flac", AssetKind.Audio)]
        [InlineData("english.srt", AssetKind.Subtitle)]
        [InlineData("font.otf", AssetKind.Font)]
        [InlineData("notes.pdf", AssetKind.Document)]
        [InlineData("mystery.xyz", AssetKind.Other)]
        [InlineData("no-extension", AssetKind.Other)]
        public void AssetKindsAreGuessedFromTheExtension(string path, AssetKind expected)
        {
            Assert.Equal(expected, ProjectFormat.GuessAssetKind(path));
        }

        [Fact]
        public void OptionalTimecodesAcceptEmptyAndReportBadText()
        {
            Assert.True(ProjectFormat.TryParseOptionalTimecode("  ", out Timecode? none, out _));
            Assert.Null(none);
            Assert.True(ProjectFormat.TryParseOptionalTimecode("01:02:03.500", out Timecode? some, out _));
            Assert.Equal(Timecode.FromMilliseconds(3_723_500), some);
            Assert.False(ProjectFormat.TryParseOptionalTimecode("soon", out _, out string? error));
            Assert.False(string.IsNullOrEmpty(error));
            Assert.Equal("01:02:03.500", ProjectFormat.FormatTimecode(some));
            Assert.Equal(string.Empty, ProjectFormat.FormatTimecode(null));
        }

        [Fact]
        public void ProbeResultsAreSummarized()
        {
            const string probe = """
                {"streams":[{"codec_type":"video","codec_name":"h264","width":1920,"height":1080},
                            {"codec_type":"audio","codec_name":"ac3","channels":6},
                            {"codec_type":"subtitle","codec_name":"hdmv_pgs_subtitle"}],
                 "format":{"duration":"5025.5"}}
                """;
            Assert.Equal("h264 1920x1080, ac3 6ch, hdmv_pgs_subtitle subtitles, 01:23:45.500", ProjectFormat.DescribeProbe(probe));
            Assert.Equal(string.Empty, ProjectFormat.DescribeProbe(null));
            Assert.Equal(string.Empty, ProjectFormat.DescribeProbe("{not json"));
            Assert.Equal(string.Empty, ProjectFormat.DescribeProbe("[1,2]"));
        }

        [Fact]
        public void EnumNamesAreSpacedForPeople()
        {
            Assert.Equal("Needs clearance", ProjectForms.Spaced(nameof(RightsStatus.NeedsClearance)));
            Assert.Equal("Full screen", ProjectForms.Spaced(nameof(MenuKind.FullScreen)));
        }

        [Fact]
        public void AssetUsersAreNamed()
        {
            Guid assetId = Guid.NewGuid();
            Guid titleId = Guid.NewGuid();
            Guid menuId = Guid.NewGuid();
            ProjectSnapshot snapshot = new()
            {
                Project = new Project { ProjectId = Guid.NewGuid(), Slug = "p", DisplayName = "P", DiscTitle = "P" },
                Titles = [new Title { TitleId = titleId, ProjectId = Guid.Empty, TitleKind = TitleKind.Feature, DisplayName = "Harbor Lights", SortOrder = 1 }],
                Segments = [new TitleSegment { TitleSegmentId = Guid.NewGuid(), TitleId = titleId, SortOrder = 1, AssetId = assetId }],
                Menus = [new Menu { MenuId = menuId, ProjectId = Guid.Empty, MenuName = "Main", BackgroundAssetId = assetId }],
            };

            IReadOnlyList<string> users = ProjectAssetsSection.UsersOf(snapshot, assetId);

            Assert.Equal(["title \"Harbor Lights\"", "menu \"Main\""], users);
            Assert.Empty(ProjectAssetsSection.UsersOf(snapshot, Guid.NewGuid()));
        }
    }
}
