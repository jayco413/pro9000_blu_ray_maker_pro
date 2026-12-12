## What and why

<!-- What does this change do, and why? Link the issue: Fixes #123 -->

## How it was tested

<!-- Commands run, tests added, platforms (Windows / Linux). For disc-format changes: libbluray tools, VLC, hardware. -->

## Checklist

- [ ] Branch is `feature/*` from `develop`, and this PR targets `develop` (release PRs: `develop` to `master`)
- [ ] `dotnet build BluRayMakerPro9000.slnx` has zero warnings and `dotnet test` passes
- [ ] New or changed behavior has tests; no real or copyrighted media added
- [ ] User documentation and `CHANGELOG.md` (*Unreleased*) updated where behavior changed
- [ ] Database changes are a new numbered SQL partial (no edits to released partials)
- [ ] No secrets, private paths or host names in code, config, tests or logs
