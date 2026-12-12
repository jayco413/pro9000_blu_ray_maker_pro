using System.Text.RegularExpressions;
using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class StudioEnumNamesTests
    {
        [Fact]
        public void ConvertsMembersToSnakeCase()
        {
            Assert.Equal("sound_effect", StudioEnumNames.ToName(AssetKind.SoundEffect));
            Assert.Equal("open_license", StudioEnumNames.ToName(RightsStatus.OpenLicense));
            Assert.Equal("full_screen", StudioEnumNames.ToName(MenuKind.FullScreen));
        }

        [Theory]
        [InlineData("needs_clearance", RightsStatus.NeedsClearance)]
        [InlineData("needs-clearance", RightsStatus.NeedsClearance)]
        [InlineData("NeedsClearance", RightsStatus.NeedsClearance)]
        [InlineData("OWNED", RightsStatus.Owned)]
        public void ParsesDatabaseAndMemberNames(string name, RightsStatus expected)
        {
            Assert.Equal(expected, StudioEnumNames.Parse<RightsStatus>(name));
        }

        [Fact]
        public void ParseListsTheAcceptedNames()
        {
            FormatException exception = Assert.Throws<FormatException>(() => StudioEnumNames.Parse<TitleKind>("movie"));
            Assert.Contains("feature, supplement, trailer, gallery", exception.Message, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(typeof(AssetKind), "ck_asset_asset_kind")]
        [InlineData(typeof(RightsStatus), "ck_asset_rights_status")]
        [InlineData(typeof(TitleKind), "ck_title_title_kind")]
        [InlineData(typeof(SegmentKind), "ck_title_segment_segment_kind")]
        [InlineData(typeof(MenuKind), "ck_menu_menu_kind")]
        [InlineData(typeof(MenuElementKind), "ck_menu_element_element_kind")]
        [InlineData(typeof(BuildStatus), "ck_build_build_status")]
        [InlineData(typeof(CheckStatus), "ck_validation_result_check_status")]
        [InlineData(typeof(VideoSystem), "ck_project_video_system")]
        public void EnumNamesMatchTheSchemaCheckConstraint(Type enumType, string constraintName)
        {
            string sql = File.ReadAllText(RepositoryFiles.TablesPartial());
            Match match = Regex.Match(
                sql,
                $@"CONSTRAINT {constraintName} CHECK \(\w+ IN\s*\((?<list>[^)]*)\)",
                RegexOptions.Singleline);
            Assert.True(match.Success, $"constraint {constraintName} not found in 010_tables.sql");
            string[] schemaNames = [.. Regex.Matches(match.Groups["list"].Value, "'([^']+)'").Select(m => m.Groups[1].Value)];

            string[] enumNames = [.. Enum.GetValues(enumType).Cast<Enum>().Select(value => ToName(enumType, value))];

            Assert.Equal(schemaNames.Order(StringComparer.Ordinal), enumNames.Order(StringComparer.Ordinal));
        }

        private static string ToName(Type enumType, Enum value)
        {
            return (string)typeof(StudioEnumNames).GetMethod(nameof(StudioEnumNames.ToName))!
                .MakeGenericMethod(enumType)
                .Invoke(null, [value])!;
        }
    }
}
