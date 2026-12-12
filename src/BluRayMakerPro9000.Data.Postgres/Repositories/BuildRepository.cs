using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores build runs (table <c>build</c>), their validation results (<c>validation_result</c>) and the stage cache
    /// (<c>build_artifact</c>).
    /// </summary>
    public sealed class BuildRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "build_id, project_id, build_status, started_date_time, finished_date_time, machine_name, project_fingerprint, iso_path, "
            + "iso_size_bytes, iso_sha256, summary::text AS summary, created_by, created_date, modified_by, modified_date";

        internal const string ResultColumns =
            "validation_result_id, build_id, check_name, check_status, detail, evidence::text AS evidence, created_by, created_date, modified_by, modified_date";

        internal const string ArtifactColumns =
            "build_artifact_id, project_id, stage_name, artifact_key, input_fingerprint, output_path, output_size_bytes, output_sha256, "
            + "tool_versions::text AS tool_versions, details::text AS details, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public BuildRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Records the start of a build.</summary>
        public async Task<Build> StartAsync(Guid projectId, string machineName, string projectFingerprint, CancellationToken cancellationToken)
        {
            return (await QuerySingleOrDefaultAsync(
                "INSERT INTO build (project_id, machine_name, project_fingerprint) VALUES (@ProjectId, @MachineName, @ProjectFingerprint) "
                + $"RETURNING {Columns}",
                new { ProjectId = projectId, MachineName = machineName, ProjectFingerprint = projectFingerprint },
                Map,
                cancellationToken).ConfigureAwait(false))!;
        }

        /// <summary>Records the end of a build.</summary>
        public async Task<Build> FinishAsync(Build build, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(build);
            return await QuerySingleOrDefaultAsync(
                "UPDATE build SET build_status = @BuildStatus, finished_date_time = coalesce(@FinishedDateTime, now()), iso_path = @IsoPath, "
                + "iso_size_bytes = @IsoSizeBytes, iso_sha256 = @IsoSha256, summary = CAST(@SummaryJson AS jsonb) "
                + $"WHERE build_id = @BuildId RETURNING {Columns}",
                new
                {
                    build.BuildId,
                    BuildStatus = StudioEnumNames.ToName(build.BuildStatus),
                    FinishedDateTime = Utc(build.FinishedDateTime),
                    build.IsoPath,
                    build.IsoSizeBytes,
                    build.IsoSha256,
                    build.SummaryJson,
                },
                Map,
                cancellationToken).ConfigureAwait(false)
                ?? throw new StudioRecordNotFoundException($"The build {build.BuildId} does not exist.");
        }

        /// <summary>Lists a project's builds, newest first.</summary>
        public Task<List<Build>> ListAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM build WHERE project_id = @ProjectId ORDER BY started_date_time DESC, build_id",
                new { ProjectId = projectId },
                Map,
                cancellationToken);
        }

        /// <summary>Records one validation result of a build.</summary>
        public async Task<ValidationResult> AddValidationResultAsync(ValidationResult result, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(result);
            return (await QuerySingleOrDefaultAsync(
                "INSERT INTO validation_result (validation_result_id, build_id, check_name, check_status, detail, evidence) "
                + "VALUES (coalesce(@Id, gen_random_uuid()), @BuildId, @CheckName, @CheckStatus, @Detail, CAST(@EvidenceJson AS jsonb)) "
                + $"RETURNING {ResultColumns}",
                new
                {
                    Id = IdOrNull(result.ValidationResultId),
                    result.BuildId,
                    result.CheckName,
                    CheckStatus = StudioEnumNames.ToName(result.CheckStatus),
                    result.Detail,
                    result.EvidenceJson,
                },
                MapResult,
                cancellationToken).ConfigureAwait(false))!;
        }

        /// <summary>Lists a build's validation results by check name.</summary>
        public Task<List<ValidationResult>> ListValidationResultsAsync(Guid buildId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {ResultColumns} FROM validation_result WHERE build_id = @BuildId ORDER BY check_name, validation_result_id",
                new { BuildId = buildId },
                MapResult,
                cancellationToken);
        }

        /// <summary>Records (or replaces) a stage cache entry, keyed by project, stage and artifact key.</summary>
        public async Task<BuildArtifact> UpsertArtifactAsync(BuildArtifact artifact, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            return (await QuerySingleOrDefaultAsync(
                "INSERT INTO build_artifact (project_id, stage_name, artifact_key, input_fingerprint, output_path, output_size_bytes, output_sha256, "
                + "tool_versions, details) VALUES (@ProjectId, @StageName, @ArtifactKey, @InputFingerprint, @OutputPath, @OutputSizeBytes, @OutputSha256, "
                + "CAST(@ToolVersionsJson AS jsonb), CAST(@DetailsJson AS jsonb)) "
                + "ON CONFLICT (project_id, stage_name, artifact_key) DO UPDATE SET input_fingerprint = EXCLUDED.input_fingerprint, "
                + "output_path = EXCLUDED.output_path, output_size_bytes = EXCLUDED.output_size_bytes, output_sha256 = EXCLUDED.output_sha256, "
                + $"tool_versions = EXCLUDED.tool_versions, details = EXCLUDED.details RETURNING {ArtifactColumns}",
                new
                {
                    artifact.ProjectId,
                    artifact.StageName,
                    artifact.ArtifactKey,
                    artifact.InputFingerprint,
                    artifact.OutputPath,
                    artifact.OutputSizeBytes,
                    artifact.OutputSha256,
                    artifact.ToolVersionsJson,
                    artifact.DetailsJson,
                },
                MapArtifact,
                cancellationToken).ConfigureAwait(false))!;
        }

        /// <summary>Finds a stage cache entry.</summary>
        public Task<BuildArtifact?> FindArtifactAsync(Guid projectId, string stageName, string artifactKey, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync(
                $"SELECT {ArtifactColumns} FROM build_artifact WHERE project_id = @ProjectId AND stage_name = @StageName AND artifact_key = @ArtifactKey",
                new { ProjectId = projectId, StageName = stageName, ArtifactKey = artifactKey },
                MapArtifact,
                cancellationToken);
        }

        internal static Build Map(StudioRow row)
        {
            return new Build
            {
                BuildId = row.Guid("build_id"),
                ProjectId = row.Guid("project_id"),
                BuildStatus = row.Enum<BuildStatus>("build_status"),
                StartedDateTime = row.DateTimeOffset("started_date_time"),
                FinishedDateTime = row.NullableDateTimeOffset("finished_date_time"),
                MachineName = row.String("machine_name"),
                ProjectFingerprint = row.String("project_fingerprint"),
                IsoPath = row.NullableString("iso_path"),
                IsoSizeBytes = row.NullableInt64("iso_size_bytes"),
                IsoSha256 = row.NullableString("iso_sha256"),
                SummaryJson = row.String("summary"),
                Audit = row.Audit(),
            };
        }

        internal static ValidationResult MapResult(StudioRow row)
        {
            return new ValidationResult
            {
                ValidationResultId = row.Guid("validation_result_id"),
                BuildId = row.Guid("build_id"),
                CheckName = row.String("check_name"),
                CheckStatus = row.Enum<CheckStatus>("check_status"),
                Detail = row.NullableString("detail"),
                EvidenceJson = row.String("evidence"),
                Audit = row.Audit(),
            };
        }

        internal static BuildArtifact MapArtifact(StudioRow row)
        {
            return new BuildArtifact
            {
                BuildArtifactId = row.Guid("build_artifact_id"),
                ProjectId = row.Guid("project_id"),
                StageName = row.String("stage_name"),
                ArtifactKey = row.String("artifact_key"),
                InputFingerprint = row.String("input_fingerprint"),
                OutputPath = row.String("output_path"),
                OutputSizeBytes = row.Int64("output_size_bytes"),
                OutputSha256 = row.NullableString("output_sha256"),
                ToolVersionsJson = row.String("tool_versions"),
                DetailsJson = row.String("details"),
                Audit = row.Audit(),
            };
        }
    }
}
