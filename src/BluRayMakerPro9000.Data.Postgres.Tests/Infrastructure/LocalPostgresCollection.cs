namespace BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure
{
    /// <summary>Shares one <see cref="LocalPostgresDatabase"/> across the integration test classes of a run.</summary>
    [CollectionDefinition(Name)]
    public sealed class LocalPostgresCollection : ICollectionFixture<LocalPostgresDatabase>
    {
        public const string Name = "Local PostgreSQL";
    }
}
