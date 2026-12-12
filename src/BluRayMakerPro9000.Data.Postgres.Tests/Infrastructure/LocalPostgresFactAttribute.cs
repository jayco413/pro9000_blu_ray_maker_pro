namespace BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure
{
    /// <summary>
    /// A fact that needs the local PostgreSQL server; it is skipped, with the reason, when the server is unreachable.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class LocalPostgresFactAttribute : FactAttribute
    {
        public LocalPostgresFactAttribute()
        {
            if (LocalPostgresServer.SkipReason is string reason)
            {
                Skip = reason;
            }
        }
    }
}
