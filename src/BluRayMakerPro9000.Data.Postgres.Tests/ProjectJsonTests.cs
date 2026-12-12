using System.Text.Json.Nodes;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    public class ProjectJsonTests
    {
        [Fact]
        public void TheSampleIsAValidProject()
        {
            ValidationReport report = ProjectValidator.Validate(SampleSnapshots.Complete("sample"));

            Assert.True(report.IsValid, string.Join("; ", report.Errors.Select(e => e.Message)));
        }

        [Fact]
        public void ExportMarksTheDatabaseAsSourceOfTruthAndHasAVersion()
        {
            JsonObject root = JsonNode.Parse(ProjectJsonWriter.Write(SampleSnapshots.Complete("sample")))!.AsObject();

            Assert.Equal("database", (string?)root["sourceOfTruth"]);
            Assert.Equal(1, (int?)root["schemaVersion"]);
            Assert.Equal("bluray-studio-project", (string?)root["format"]);
        }

        [Fact]
        public void WriteReadWriteIsByteIdentical()
        {
            string first = ProjectJsonWriter.Write(SampleSnapshots.Complete("sample"));

            string second = ProjectJsonWriter.Write(ProjectJsonReader.Read(first));

            Assert.Equal(first, second);
        }

        [Fact]
        public void ExportDoesNotDependOnRowOrder()
        {
            ProjectSnapshot snapshot = SampleSnapshots.Complete("sample");
            ProjectSnapshot shuffled = snapshot with
            {
                Assets = [.. snapshot.Assets.Reverse()],
                Titles = [.. snapshot.Titles.Reverse()],
                Chapters = [.. snapshot.Chapters.Reverse()],
                AudioTracks = [.. snapshot.AudioTracks.Reverse()],
                MenuElements = [.. snapshot.MenuElements.Reverse()],
            };

            Assert.Equal(ProjectJsonWriter.Write(snapshot), ProjectJsonWriter.Write(shuffled));
        }

        [Fact]
        public void MembersAreSortedAtEveryLevelWithLfLineEnds()
        {
            string json = ProjectJsonWriter.Write(SampleSnapshots.Complete("sample"));

            Assert.DoesNotContain("\r", json, StringComparison.Ordinal);
            Assert.EndsWith("}\n", json, StringComparison.Ordinal);
            Assert.True(
                json.IndexOf("\"alpha\"", StringComparison.Ordinal) < json.IndexOf("\"zeta\"", StringComparison.Ordinal),
                "embedded settings keep sorted keys");
            Assert.True(
                json.IndexOf("\"assets\"", StringComparison.Ordinal) < json.IndexOf("\"format\"", StringComparison.Ordinal),
                "root members are sorted");
            Assert.Contains("Cross-Town \u00e9dition", json, StringComparison.Ordinal);
        }

        [Fact]
        public void InlineContentRoundTripsAsBase64()
        {
            ProjectSnapshot read = ProjectJsonReader.Read(ProjectJsonWriter.Write(SampleSnapshots.Complete("sample")));

            Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0, 1, 2], read.Assets.Single(a => a.ContentType == "image/png").Content);
        }

        [Theory]
        [InlineData("[]", "not a JSON object")]
        [InlineData("{\"format\":\"something-else\",\"schemaVersion\":1}", "not a Blu Ray Maker Pro 9000 project export")]
        [InlineData("{\"format\":\"bluray-studio-project\",\"schemaVersion\":2}", "schema version 2")]
        [InlineData("{\"format\":\"bluray-studio-project\",\"schemaVersion\":1}", "'project' is missing")]
        [InlineData("{oops", "not valid JSON")]
        public void ReaderRefusesOtherFilesWithAReason(string json, string expected)
        {
            ProjectExportFormatException exception = Assert.Throws<ProjectExportFormatException>(() => ProjectJsonReader.Read(json));

            Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void NewIdsAreConsistentIncludingActionReferences()
        {
            ProjectSnapshot original = SampleSnapshots.Complete("sample");

            ProjectSnapshot copy = ProjectSnapshotIdRemapper.AssignNewIds(original, Guid.NewGuid);

            Assert.NotEqual(original.Project.ProjectId, copy.Project.ProjectId);
            HashSet<Guid> originalIds = [.. original.Titles.Select(t => t.TitleId), .. original.Menus.Select(m => m.MenuId)];
            Assert.DoesNotContain(copy.Titles, t => originalIds.Contains(t.TitleId));
            Assert.True(ProjectValidator.Validate(copy).IsValid, "references still resolve after remapping");
            Assert.Contains(copy.Titles[1].TitleId.ToString(), copy.Titles[0].EndActionJson, StringComparison.Ordinal);
            Assert.Equal(copy.Menus[0].MenuId, copy.Project.TopMenuId);
        }
    }
}
