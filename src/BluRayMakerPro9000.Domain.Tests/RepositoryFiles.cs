namespace BluRayMakerPro9000.Domain.Tests
{
    /// <summary>Locates files of the repository from the test output folder.</summary>
    internal static class RepositoryFiles
    {
        public static string Root()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BluRayMakerPro9000.slnx")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found above the test output.");
        }

        public static string TablesPartial()
        {
            return Path.Combine(Root(), "database", "bluraystudio", "postgresql", "010_tables.sql");
        }
    }
}
