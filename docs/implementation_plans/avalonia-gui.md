# Implementation plan: Avalonia GUI (2026-12-12)

## Request

Build the desktop GUI (until then an empty shell), modeled on the classic toolbar and window-in-window layout of
another of the maintainer's apps, using Avalonia so that it also runs on Linux; put the MDI support in its own
reusable NuGet package; test the GUI on real Windows and Linux desktops (two test VMs). ADR-0005 records the
decisions.

## Work and delegation

| Part | Who | Branch | Result |
|---|---|---|---|
| JayCo413.AvaloniaMdi package (separate repo) | [Model: anthropic/claude-opus-5-5] main session | AvaloniaMdi `feature/initial-mdi-package` | 50 tests; VM GUI tests 16/16 Ubuntu, 19/19 Windows |
| Menu/project editing services, Linux secret source | [Model: anthropic/claude-sonnet-5-5] Agent tool | `feature/gui-services` | merged; 389 tests at the time |
| Plan navigator, plan lint, plan images, disc budget | [Model: anthropic/claude-opus-5-5] Agent tool | `feature/plan-tools` | merged; 5 real-plan tests |
| Shell: main window, toolbar, keyword bar, catalog, Welcome/Projects/Doctor/Help/About, UI state file | [Model: anthropic/claude-opus-5-5] main session | `feature/gui` | — |
| Plan windows: Preview with remote, Check, Budget, Build (`gui-plan-windows.md`) | [Model: anthropic/claude-opus-5-5] Agent tool | `feature/gui-plan-windows` | merged |
| Project explorer and WYSIWYG menu designer (`gui-project-windows.md`) | [Model: anthropic/claude-opus-5-5] Agent tool | `feature/gui-project-windows` | merged |
| Real-desktop GUI test on both VMs, MSI rebuild and VM install | [Model: anthropic/claude-opus-5-5] main session | `feature/gui` | below |

Each delegated branch was merged by the main session and checked with a full build and test run before the next step.

## Validation (2026-12-12, all on `feature/gui` after the merges)

- `dotnet build BluRayMakerPro9000.slnx`: 0 warnings, 0 errors.
- `dotnet test BluRayMakerPro9000.slnx` with the loopback test PostgreSQL up: Domain 94, AppSupport 92, Cli 28,
  Authoring 201, Ui 87, Data.Postgres 57; 559 passed, 0 failed, 0 skipped (Media.Tests has no tests, as before).
- `tools/vm-gui-test/gui_test.py` (real input; the app's UI state file is checked after every step; a real
  production disc plan copied into each VM; no database configured on the VMs):
  - Ubuntu 24.04 VM, xdotool: 17 of 17 passed.
  - Windows 11 VM, Hyper-V synthetic input: 17 of 17 passed.
  Checks: Welcome on start, settings-missing message, toolbar, Go-to bar opens a plan preview, remote Right/OK/Top
  Menu drive the real menus, Check, Doctor and Projects explain the missing settings, Ctrl+Tab, Ctrl+F4,
  double-click maximize, no unhandled exceptions.
- Screenshots of both runs inspected.
- MSI rebuilt: 0 warnings, 42 MB, 285 files with the Avalonia native libraries. Installed silently on the Windows 11
  test VM: exit 0, GUI and `bdmaker` installed, Start menu shortcut, folder on the machine PATH, one installed entry
  (0.1.0.0), `bdmaker --help` runs, the installed GUI starts.

## Problems found and fixed

- First Ubuntu runs failed: GNOME had locked the session (input swallowed); `ubuntu-unlock.sh` turns idle locking off.
- On a 1024x768 screen the main window was larger than the screen and the Welcome window overflowed the desktop: the
  app now starts maximized when its default size does not fit, and opens Welcome after layout.
- Keyword bar buttons were hard to read on the dark bar: restyled.
- The Check window reports 10 errors for the production plan on the VMs and 0 on the development host: the plan names
  its five menu clips and five menu audio tracks by absolute paths that only exist on the host. Correct behavior;
  disc plans should use paths relative to the plan where possible.

## Open

- Linux .deb package.
- Views are code-built without MVVM view models (guideline deviation, see SOLUTION_ARCHITECTURE_GUIDELINES.md).
- A disc build with real clips has not been run from the GUI; the build window's success path is untested end to end.
- Menu designer: element art (normal/selected/activated images), auto-action flag; importing an existing disc plan
  into a database project so an existing disc's menus can be edited in the designer.
- The MSI install was tested on the VM only.
