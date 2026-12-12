# Implementation Plan: GUI disc-plan windows (Preview, Check, Budget, Build)

## Objective and request summary

Replace the placeholder disc-plan windows of the Avalonia GUI (`BluRayMakerPro9000/Shell/StudioWindows.Plan.cs`) with
four working windows built on the existing back end:

1. **Preview**: a remote-control simulator over `PlanNavigator` (menu drawn at 16:9 from the plan's background PNG and
   raw RGBA button images; title card with the in-film hint; on-screen remote, keyboard, clickable buttons; event log;
   state and register summary). Bad plans show their error instead of crashing.
2. **Check**: `PlanValidator` issues with colored severity, location and message; summary; Check again.
3. **Budget**: `DiscBudgetCalculator` with a remembered clips folder (found near the plan or asked for), an optional
   built disc, title and menu sizes, totals, a capacity bar, an over-budget warning and the problems.
4. **Build**: `DiscBuilder.Build` and `InFilmMenuInjector.InjectAll` on a background thread with a live report log,
   Cancel where possible (injection, between titles), read-only and source-folder protection, and a confirmation
   before replacing a non-empty output folder.

Delegated by the parent Claude Code session  to this child session with the brief above; work only in the
worktree below, commit there, no push or merge.

## Branch and workspace

- Worktree: a separate git worktree (`gui-plan-windows`), branch `feature/gui-plan-windows`
  (from `feature/gui` at `af0281d`).
- Operational workspace (outside the repository): `Temp\preview-main.png` screenshot, temp
  nuget.config for restore if needed).
- Not touched: the main checkout, other worktrees,
  `StudioWindows.Project.cs` and the project windows (owned by another agent), the read-only media roots.

## Delegation record

```yaml
- duty: GUI disc-plan windows (Preview, Check, Budget, Build) with UI tests and user documentation
  routing: "[Model: anthropic/claude-opus-5-5]"
  delegated_by: parent Claude Code session , Agent tool
  child: Claude Code subagent, model anthropic/claude-opus-5-5
  harness_note: Claude Code session; no OpenCode Task tool. Delegation recorded here as CLAUDE.md directs.
  may_modify_files: yes, only in the gui-plan-windows worktree
  expected_output: committed branch feature/gui-plan-windows; report with files, real test numbers, screenshot path
  verification: dotnet build BluRayMakerPro9000.slnx (0 warnings); dotnet test (all pass); screenshot inspected
```

## Applicability Summary

- [x] Applicable - `AGENTS.md` (repo + shared): source media read only (the real plan is opened read only; nothing is
  written under a media root); workspace artifacts under the operational workspace.
- [x] Applicable - `CHECKIN_GUIDELINES.md`: feature branch in a worktree; commit after validation; no push, PR or merge
  requested.
- [x] Applicable (adapted) - `MODEL_DELEGATION_GUIDELINES.md`: this session is itself the delegated child (Claude Code,
  no OpenCode); no further delegation.
- [x] Applicable - `IMPLEMENTATION_PLAN_GUIDELINES.md`: this file.
- [x] Applicable - `CSHARP_GUIDELINES.md`: one class per file, brace namespaces, XML docs on public members,
  presentation logic in small testable formatters, file system behind the existing abstractions where practical.
- [x] Applicable (by analogy) - `DESKTOP_WPF_GUIDELINES.md`: the GUI is Avalonia, not WPF; the same rules apply
  (runtime smoke/interaction tests instantiate each view; hit-testable surfaces get a click test; concise inline
  errors; mutable user state in LocalApplicationData; tests use temp folders, never the user's files).
- [x] Not applicable - `JAVA_DESKTOP_GUIDELINES.md`: no Java.
- [x] Applicable - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: new test project only (`IsPackable=false`, inherits
  `Directory.Build.props`); no version change.
- [x] Not applicable - `JAVASCRIPT_GUIDELINES.md`, `CSS_GUIDELINES.md`, `HTML_FRONTEND_GUIDELINES.md`,
  `WEB_DEVELOPMENT_GUIDELINES.md`: no web code.
- [x] Not applicable - `DATABASE_GUIDELINES.md`: the plan windows do not use the database.
- [x] Applicable - `USER_DOCUMENTATION_GUIDELINES.md`: new feature page under `User Documentation/BluRayMakerPro9000/`
  linked from its `INDEX.md`, added to the solution's documentation folder.
- [x] Applicable - `SAVE_FILE_GUIDELINES.md` (checked): the remembered plan folders file is a small per-user settings
  cache in LocalApplicationData, not a project/save file; an unreadable file is ignored. Plans are never written.
- [x] Applicable - `SOLUTION_STRUCTURE_GUIDELINES.md`: the new test project goes in the solution's `/Tests/` folder.
- [x] Not applicable - `WINDOWS_INSTALLER_GUIDELINES.md`: no packaging input changes (the GUI exe already ships).
- [x] Applicable - `Project Specific Guidelines/MEDIA_AND_SOURCE_GUIDELINES.md`: Build refuses outputs under
  `MediaRoots:ReadOnly` and outputs inside/around the source folders.

## Implementation checklist

- [x] [Model: anthropic/claude-opus-5-5] Plan file (this).
- [x] [Model: anthropic/claude-opus-5-5] `PlanNavigator.Click(buttonId)` (pointer select + activate, as libbluray's
  mouse select) with tests, so clicking a menu button works like a player.
- [x] [Model: anthropic/claude-opus-5-5] Shared plan-window helpers: plan loading, remembered folders, clips-folder
  finder, output-folder rules, preview text formatting.
- [x] [Model: anthropic/claude-opus-5-5] Preview window.
- [x] [Model: anthropic/claude-opus-5-5] Check window.
- [x] [Model: anthropic/claude-opus-5-5] Budget window.
- [x] [Model: anthropic/claude-opus-5-5] Build window.
- [x] [Model: anthropic/claude-opus-5-5] `StudioWindows.Plan.cs` wired to the new views.
- [x] [Model: anthropic/claude-opus-5-5] `tests/BluRayMakerPro9000.Ui.Tests` (headless Skia) with synthetic-plan tests
  and the read-only real-plan screenshot test; added to the solution.
- [x] [Model: anthropic/claude-opus-5-5] User documentation page.
- [x] [Model: anthropic/claude-opus-5-5] Build (0 warnings), all tests, screenshot inspected, commit.

## Affected code paths and verification

| Path | Verification |
|---|---|
| `PlanNavigator.Click` | Authoring.Tests `PlanNavigatorClickTests` (6 tests): pass |
| Preview view (render, 16:9 fit, remote, keyboard, click, labels not clickable, title card, in-film hint, still menu, missing image, bad and non-compiling plans) | Ui.Tests `PlanPreviewTests` (12): pass |
| Check view (clean plan, issues with severity/location, check again, unreadable plan, formatting) | Ui.Tests `PlanCheckTests` (5): pass |
| Budget view (clips found and remembered, asks once, chosen folder and problems, built disc measured, bar colors and over-budget line, folder memory persistence) | Ui.Tests `PlanBudgetTests` (6): pass |
| Build view (clips shown, disc inside clips refused, in-film plan needs injected clips, non-empty folder kept on No, background run failure shown, injection rules, failed injection) | Ui.Tests `PlanBuildTests` (7): pass |
| Output-folder rules (read-only root, source nesting), clips finder, preview text | Ui.Tests `PlanHelperTests` (5): pass |
| Real plan render (read only) | Ui.Tests `PlanRealPreviewTests` (1): pass; screenshots `Temp/preview-main.png` in the operational workspace and `preview-title-hint.png` inspected: buttons sit on their background panels, the hint is top right |
| Successful disc build / injection end to end, injection Cancel | Not automated: needs real tsMuxeR clips (CLIPINF); only the failure path and the refusals are tested. Manual run recommended. |

## Validation record

Affected areas: back end (one new `PlanNavigator` method), desktop UI (new views), solution (new test project),
documentation.

- `dotnet build BluRayMakerPro9000.slnx`: 0 warnings, 0 errors.
- `dotnet test BluRayMakerPro9000.slnx`: Domain 94/94, Cli 28/28, Authoring 201/201 (includes the real-plan tests,
  real plan present), AppSupport 92/92, Ui 36/36, Data.Postgres 57/57 (loopback WSL PostgreSQL was up; none skipped).
  Media.Tests reports "No test is available" (pre-existing: the project has no tests).
- Mutation check: drawing no buttons makes `TheMenuIsDrawnFromTheBackgroundAndTheButtonImages` fail (Film pixel
  read the background color); restored, it passes.
- Repaired during the work: `CapacityBar.Margin` hid `Layoutable.Margin` (CS0108); obsolete `Bitmap.Save(string)`
  (CS0618) in the test helper; a disposed bitmap drawn after the view was disposed (the screen is now cleared first);
  overlapping check/budget runs (a newer run now wins); unreadable remote key labels (restyled); clipped log lines
  (wrap).
- No live external verification needed: no database or external API path changed.

## Deviations

- Added `PlanNavigator.Click(buttonId)` to the Authoring library (the brief said the back end exists): clicking a
  menu button needs a pointer select + activate that the navigator did not offer, and finding an arrow path in the GUI
  would have run auto-action buttons along the way. Mirrors libbluray's mouse select + activate; 6 tests.
- No shell changes besides `StudioWindows.Plan.cs`: the remembered folders live in a `PlanFolders` property declared in
  that partial file.
- Keyboard: Escape = Back (a real remote's Return) and Home = Top Menu, documented in the user guide and tooltips.
- The Ui.Tests project references the GUI executable project (test projects are not endpoints) and uses the real
  `App` (theme and shell styles) on the headless Skia platform.

## Lessons Learned

- Avalonia controls built in code have no name scope: tests find them through the logical tree, not `FindNameScope`.
- A control that draws cached bitmaps must be cleared before the bitmaps are disposed, or a pending render throws
  `ObjectDisposedException`. Project-specific; kept in this plan (no shared guideline covers Avalonia).
- `List<T>.Add` raises the count before storing the item, so a UI following a worker's report list must tolerate a
  not-yet-written last entry (handled in `PlanBuildView.Follow`).

## Commits

- `aa6a821` GUI: disc plan windows (preview, check, budget, build) on `feature/gui-plan-windows`.
- This plan update (commit hash record).

## Pull requests

None (not requested).
