# Implementation Plan: GUI project windows (project explorer, menu designer)

## Objective and request summary

Replace the placeholder project (database) windows of the Avalonia GUI (`BluRayMakerPro9000/Shell/StudioWindows.Project.cs`):

1. **Project explorer**: a navigation panel on the left (Overview, Titles, Chapters, Assets, Validation, and a "Menus..."
   link) with the section on the right, each with its own bottom button strip. It edits through `StudioProjectService`:
   project settings, titles (add from an asset with in/out timecodes, edit, delete after confirming), chapters (with rule
   warnings), assets (record a path only; edit the label, rights and notes; delete after confirming and showing who
   still uses the asset) and validation (colored severity). If the explorer is already open, asking for it again
   switches it to the requested tab.
2. **Menu designer**: a WYSIWYG 1920x1080 canvas scaled to 16:9, with the background image (a readable PNG/JPEG) or a
   dark grey frame, title-safe (90%) and action-safe (93%) guides, and elements drawn as labeled rectangles. Click
   selects, dragging moves, the corner handle resizes (8-px snap, Shift turns snapping off), and arrow keys nudge.
   A property panel edits the name, kind, label, X/Y/W/H, Up/Down/Left/Right neighbours, the action JSON (validated as
   you type) and the default element. Menus, pages and elements can be added and deleted. Save writes through
   `StudioMenuService`, and refused edits list their issues. A "Show navigation" toggle draws the links as arrows.

Delegated by the parent Claude Code session  to this child session. Work only in the worktree below, and
commit there. No push or merge.

## Branch and workspace

- Worktree: a separate git worktree (`gui-project-windows`), branch `feature/gui-project-windows`
  (from `feature/gui` at `af0281d`; `feature/gui` merged back in after the plan windows landed, at the lead's request).
- Operational workspace (outside the repository): `Temp/` (`menu-designer.png` screenshot, `ui-tests\`
  scratch files that stand in for media). Restore used a temporary nuget.config with absolute local package paths in
  the session scratchpad (not committed).
- Not touched: the main checkout, other worktrees, `StudioWindows.Plan.cs`, the plan windows, any media path.

## Delegation record

```yaml
- duty: GUI project explorer and menu designer with UI tests and user documentation
  routing: "[Model: anthropic/claude-opus-5-5]"
  delegated_by: parent Claude Code session , Agent tool
  child: Claude Code subagent, model anthropic/claude-opus-5-5
  harness_note: Claude Code session; no OpenCode Task tool. Delegation recorded here as CLAUDE.md directs.
  may_modify_files: yes, only in the gui-project-windows worktree
  expected_output: committed branch feature/gui-project-windows; report with files, real test numbers, screenshot path
  verification: dotnet build BluRayMakerPro9000.slnx (0 warnings); dotnet test with the loopback test DB up; screenshot inspected
```

## Applicability Summary

- [x] Applicable - `AGENTS.md` (repo + shared): source media are read only. Adding an asset reads metadata only, and
  background images are opened read-only and shared. Test "media" are scratch files under the operational workspace.
- [x] Applicable - `CHECKIN_GUIDELINES.md`: feature branch in a worktree; commit after validation; no push, PR or merge.
- [x] Applicable (adapted) - `MODEL_DELEGATION_GUIDELINES.md`: this session is the delegated child; no further delegation.
- [x] Applicable - `IMPLEMENTATION_PLAN_GUIDELINES.md`: this file.
- [x] Applicable - `CSHARP_GUIDELINES.md`: one top-level type per file, brace namespaces, XML docs, pure logic in static
  helpers (`MenuCanvasGeometry`, `CanvasFit`, `ProjectFormat`) with unit tests, warnings as errors.
- [x] Applicable (by analogy) - `DESKTOP_WPF_GUIDELINES.md`: Avalonia, not WPF. Named controls with automation names;
  errors shown inline and never crash the app; interaction tests drive the real views (headless mouse and keyboard).
- [x] Applicable - `DATABASE_GUIDELINES.md` / `STUDIO_DATABASE_GUIDELINES.md`: all writes go through the services
  (validation, row versions). A row-version conflict reloads and tells the user. Tests use only a throwaway database
  on the loopback test PostgreSQL, and the fixture refuses any non-loopback host.
- [x] Applicable - `USER_DOCUMENTATION_GUIDELINES.md`: `User Documentation/BluRayMakerPro9000/Project Windows.md`,
  linked from `INDEX.md`.
- [x] Applicable - `SOLUTION_STRUCTURE_GUIDELINES.md`: views under `BluRayMakerPro9000/Windows/Project/`, tests in the
  shared `tests/BluRayMakerPro9000.Ui.Tests` (already in the solution from the plan-windows merge).
- [x] Applicable - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: no package or version changes in product projects.
- [x] Applicable - `INFRASTRUCTURE_CREDENTIALS_GUIDELINES.md`: no secrets. The test session reads an empty password
  (trust authentication on 127.0.0.1 only).
- [x] Not applicable - `JAVASCRIPT_GUIDELINES.md`, `CSS_GUIDELINES.md`, `HTML_FRONTEND_GUIDELINES.md`,
  `WEB_DEVELOPMENT_GUIDELINES.md`, `JAVA_DESKTOP_GUIDELINES.md` (no web or Java), `SAVE_FILE_GUIDELINES.md` (no file
  format change), `WINDOWS_INSTALLER_GUIDELINES.md` (no packaging input changed).

## Design decisions

- Namespace `BluRayMakerPro9000.Windows.ProjectWindows` for the folder `Windows/Project/`. A namespace named `Project`
  would shadow the `Domain.Models.Project` type for every view in `BluRayMakerPro9000.Windows`, including views other
  agents write.
- Forms are inline, with no modal editors, so headless tests can drive them. Questions go through
  `IStudioShell.ConfirmAsync` (scripted in tests).
- Each explorer section derives from `ProjectSection`, whose `RunAsync` lists a `StudioValidationException`'s issues,
  reloads after a `ConcurrencyConflictException` with a message, and shows any other failure inline.
- The designer keeps edits on screen until Save. Save updates the changed menu, page and elements, then the default
  element (`SetDefaultElementAsync`). It collects refusals and keeps the refused edits on screen. Adding, deleting and
  switching menus or pages save first; closing with unsaved changes asks first (hooked to `MdiWindow.Closing`).
- The designer's top-bar hint does not wrap, and the "Unsaved changes" label has a fixed width. Before this fix, the
  label appearing mid-drag made the hint wrap, which shrank the canvas and moved it under the pointer. A drag test
  caught it.
- The canvas arrow keys move 8 px (grid), or 1 px with Shift.

## Implementation checklist

- [x] [Model: anthropic/claude-opus-5-5] Read guidelines, shell, services and domain models.
- [x] [Model: anthropic/claude-opus-5-5] Pure helpers: `CanvasFit`, `MenuCanvasGeometry`, `ProjectFormat`, `Choice<T>`, `ProjectForms`.
- [x] [Model: anthropic/claude-opus-5-5] Explorer: `ProjectExplorerView`, `ProjectSection`, Overview/Titles/Chapters/Assets/Validation sections.
- [x] [Model: anthropic/claude-opus-5-5] Designer: `MenuCanvas`, `MenuDesignerView`; `StudioWindows.Project.cs` wiring (tab switch, close guard).
- [x] [Model: anthropic/claude-opus-5-5] UI tests (`Project*Tests.cs`, `MenuDesigner*Tests.cs`, `ProjectTest*` helpers, `ProjectTestDatabase` assembly fixture).
- [x] [Model: anthropic/claude-opus-5-5] Merge `feature/gui` (plan windows). Keep its test project file and `UiTestApp`, and drop the duplicate TestApp.
- [x] [Model: anthropic/claude-opus-5-5] User documentation; this plan; commit.

## Code path inventory

- `BluRayMakerPro9000/Shell/StudioWindows.Project.cs`: `ProjectExplorer` (calls `ShowTab` on an existing window),
  `MenuDesigner` (hooks `Closing` once).
- `BluRayMakerPro9000/Windows/Project/*.cs`: new views and helpers (listed above).
- Reached through the shell: `MainWindow.OpenProjectAsync`, the keyword bar (`titles`, `chapters`, `assets`,
  `validate`, `menus`), the Projects window (double-click), the New Project dialog.
- Services used: `StudioProjectService` (GetSnapshot, ListTitles, Add/Update/DeleteTitle, Add/Update/DeleteChapter,
  ListChapters, Add/Update/DeleteAsset, ListAssets, UpdateProject, Validate) and `StudioMenuService` (ListMenus,
  GetMenu, Add/Update/Delete Menu/Page/Element, SetDefaultElement). No service or schema changes.

## Validation record

Test database: `MSYS_NO_PATHCONV=1 wsl -d Ubuntu -u root -- bash scripts/wsl/setup-local-test-postgres.sh` (ready on
127.0.0.1:5432), kept reachable with a background `wsl -d Ubuntu -u root -- sleep 6000`.

- `dotnet build BluRayMakerPro9000.slnx` after the merge: 0 warnings, 0 errors.
- `dotnet test BluRayMakerPro9000.slnx` after the merge: Domain 94, Cli 28, AppSupport 92, Authoring 201, Ui 87 (this
  branch's project-window tests plus the plan-window tests), Data.Postgres 57. All passed, none skipped.
  `BluRayMakerPro9000.Media.Tests` reports "No test is available"; that predates this branch.
- Before the merge, the Ui test project on its own had 51 tests: 4 failed on the first run (two wrong expectations in
  my geometry tests, jsonb whitespace normalization, and the real layout-shift bug above), then 51/51 passed.
- Screenshot `Temp/menu-designer.png` in the operational workspace inspected. This led to one fix: the
  action-safe label moved to the bottom edge because it overlapped the title-safe label.

## Open items

- A title's segments cannot be edited in the GUI: the service has no segment update. Adding a title creates its first
  segment.
- Element art (normal/selected/activated assets) and the auto-action flag are not editable in the designer yet.
  Elements are drawn as rectangles, not with their art.
- The designer does not simulate remote navigation; the disc-plan Preview window does that for built plans.

## Check-in

- Commits on `feature/gui-project-windows`, including the merge of `feature/gui`. Not pushed, no PR (not requested).
