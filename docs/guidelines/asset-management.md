# Asset management

## Scope

Handling of source media, intermediate files and design assets: read-only protection, workspaces, fingerprints, inventory,
rights, and the content manifest. Applies to people, agents, the CLI/GUI and every external tool the tool launches.

## Requirements

1. **[TOOL-ENFORCED]** Sources are read-only. List every source location (archive drives, network shares, synced cloud
   folders, other repositories) in `MediaRoots:ReadOnly`. Never modify, move, rename, delete, overwrite or touch
   timestamps of a source; never let a tool write sidecars beside them.
2. **[TOOL-ENFORCED]** Outputs always use absolute paths inside the workspaces: `<Workspace:MediaRoot>/<project>/`
   (encodes, streams, menu renders, BDMV and ISO staging), `<Workspace:OperationalRoot>` (logs, temp, builds), or
   repo-local gitignored `workspace/`, `cache/`, `output/`. Blu Ray Maker Pro 9000 refuses any output path under a
   configured read-only root (`MediaRoots:ReadOnly`) before it writes anything.
3. **[RECOMMENDED]** Fingerprint each source: size + last-write time + SHA-256 of the first and last 16 MiB + ffprobe
   duration. A full SHA-256 is computed once in the background, stored in the database, and is what reports cite.
   (`bdmaker asset add` records size and modification time today; hashing and probing are planned, see
   `docs/ROADMAP.md`.)
4. **[RECOMMENDED]** Encode from original masters, not from web delivery masters (those are lossy and processed; use
   them as reference only). Reuse verified timing data (captions, chapter marks) after checking alignment against the
   chosen source.
5. **[RECOMMENDED]** Every asset has a rights status (`bdmaker asset add --rights`): `owned`, `licensed` (license on
   file), `open_license`, `needs_clearance`, `unknown` or `excluded`. Only `owned`, `licensed` and `open_license`
   assets belong in a release build. Third-party music or imagery stays `needs_clearance` until the rights holder's
   permission is on file.
6. **[RECOMMENDED]** Exclude material with unclear rights, for example third-party stock VFX elements found in a
   post-production folder.
7. **[RECOMMENDED]** Do not upload film assets to external services, buy media or burn discs as a side effect of an
   automated run; these are deliberate, authorized steps.
8. **[RECOMMENDED]** The final content manifest lists every included item with source path, fingerprint, rights
   status, selection reason and processing applied; items not included are listed with the reason.
9. **[DECISION]** Design assets (buttons, fonts, UI sounds <= 16 MiB) may live in the database as `bytea`; media
   stay on disk and are referenced by path + fingerprint. Fonts carry a license note.
10. **[RECOMMENDED]** Files in synced cloud folders may be online-only: reads stream them. Budget time, never prefetch
    whole folders.

## Recommended practices

- Register every source with `bdmaker asset add` before using it in a title; keep the project in the database and its
  deterministic JSON export (`bdmaker project export`) in the production's repository.
- Check free space before expensive stages.
- Name workspace outputs `<project>/<stage>/<fingerprint-prefix>-<name>` so stale artifacts are never mistaken for current.
- Keep a per-source "known defects" note (for example DV dropouts, a clip with invalid timecode).

## Prohibited / discouraged practices

- `ffmpeg -y` with a relative or ambiguous output path; running tools with a source folder as current directory.
- Opening source files read-write; "fixing" a source in place; re-saving a project file in an editor beside the source.
- Using the largest or newest file as the master without verification.
- Including unverified-rights material, or placeholder/AI-generated material presented as archival.
- Copying film assets into a repository (only small design assets and `library/INDEX.md` are committed here).

## Rationale

Sources are often the only copies of irreplaceable work; one stray write destroys history. Fingerprints let the cache
decide what to rebuild and let reports prove which exact bytes became the disc. Rights status turns "unclear" into a
build-time gate instead of a memory.

## Implementation examples

Fingerprint record (JSON): `{ "path": "/archive/feature_a/final.dv", "size": 1234567890, "lastWriteUtc": "...",
"sha256Head16MiB": "...", "sha256Tail16MiB": "...", "durationS": 4746.2, "sha256Full": "..." }`.
Safe ffmpeg invocation: `ffmpeg -n -i "<source>" ... "<Workspace:MediaRoot>/<project>/encode/feature_a.y4m"` (use `-n`
to refuse overwrites; the output is absolute and under the workspace).
Rights columns: `asset, film, role, rightsStatus, evidence, decidedBy, date`.

## Validation procedure

1. Before and after a build, compare source fingerprints (size + last-write + head/tail hashes); any change is a stop-ship
   incident.
2. `bdmaker doctor` reports the configured `MediaRoots:ReadOnly`; unit tests check that an output path under a
   read-only root is rejected.
3. Scan the workspace and source folders for unexpected new files (sidecars such as `.ffindex`, `.lwi`, `.sfk`) after
   each indexing tool run.
4. Manifest check: every item in the BDMV has a manifest row with an acceptable rights status.
5. `git status` shows no media files; `.gitignore` covers `workspace/ cache/ output/ tools/bin/ library/files/`.

## References

- `Project Specific Guidelines/MEDIA_AND_SOURCE_GUIDELINES.md`; [archival-preservation.md](archival-preservation.md).
- `Project Specific Guidelines/STUDIO_DATABASE_GUIDELINES.md` (what the database may store).
