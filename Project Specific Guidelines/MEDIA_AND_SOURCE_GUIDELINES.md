# Media and Source Guidelines

## 1. Read-only sources

- Source media are read-only: every folder listed in `MediaRoots:ReadOnly` (archive drives, cloud-synced folders,
  other repositories). Open them read-only; never write, rename, touch timestamps, or let a tool create sidecars
  beside them (for example, no `ffmpeg -y` with an output path that could resolve into a source folder; outputs are
  always absolute paths in a workspace).
- The tool rejects any output path under a configured read-only root before a stage starts.

## 2. Workspaces

| Location | Holds |
|---|---|
| `Workspace:MediaRoot` `/<project>/` | Encodes, streams, menu renders, BDMV staging, image staging (large). |
| `Workspace:OperationalRoot` | Logs, temp files, builds. |
| repo `output/` | The final image, checksum and release reports for the current build (gitignored). |
| repo `workspace/`, `cache/` | Small local scratch (gitignored). |

Both workspace settings are described in [CONFIGURATION.md](../User%20Documentation/CONFIGURATION.md).

## 3. Fingerprints

- A source's fingerprint is size + last-write time + SHA-256 of the first and last 16 MiB + duration from ffprobe. A
  full SHA-256 is computed once (background) and stored; it is what reports cite.
- Cloud-synced files may be online-only; reading streams them. Budget time for this and never prefetch whole folders.

## 4. Quality rules

- Encode from the original sources, not from web delivery masters (those are lossy and processed). Reuse verified
  timing data (captions, chapter marks) from previous work, after checking alignment.
- No upscaling SD to HD for marketing, no aggressive denoise/sharpen, no frame interpolation, no generative
  restoration. Required conversions use the least destructive compliant path and are documented per title in the
  production's encoding report.
- Never commit media to this repository. Tests use synthetic media.
