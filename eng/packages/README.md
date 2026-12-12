# Vendored NuGet packages

These packages are not on nuget.org yet, so they are committed here and `nuget.config` uses this folder as a package
source (mapped to `JayCo413.*`). All of them are MIT-licensed.

| Package | Version | What it is | Source repository |
|---|---|---|---|
| `JayCo413.DataManager.Base` | 2.1.1 | Database access, migrations (SQL partial loader) and helpers | https://github.com/jayco413/jayco413_data_manager |
| `JayCo413.DataManager.PostgreSql` | 2.1.1 | The PostgreSQL provider of DataManager (depends on Base and Npgsql) | https://github.com/jayco413/jayco413_data_manager |
| `JayCo413.AvaloniaMdi` | 1.0.0 | Window-in-window (MDI) host for Avalonia, used by the GUI | https://github.com/jayco413/jayco413_avalonia_mdi |

The files were built from those repositories' sources at the released versions (DataManager 2.1.1 at commit
`a85c7b1`, AvaloniaMdi 1.0.0 at `681afec`) as deterministic builds with source paths mapped to `/_/`, so they carry no
build machine paths (AvaloniaMdi without a PDB, because the Avalonia XAML compiler keeps the raw path). The
`projectUrl` inside them still shows the repositories' former names. Their other dependencies (Dapper, Npgsql, Avalonia, ...) come from nuget.org.

`nuget.config` maps `JayCo413.*` to this folder only. Once these packages are published on nuget.org, delete this
folder and the `VendoredPackages` source, and map `JayCo413.*` to nuget.org.

To update a package: in its repository run `dotnet pack -c Release -p:ContinuousIntegrationBuild=true
"-p:PathMap=<repository folder>\=/_/"` (add `-p:DebugType=none` for Avalonia libraries), copy the `.nupkg` here,
remove the old version, update the `PackageReference` versions, and run `bash eng/check-portability.sh` (it also looks
inside the packages).
