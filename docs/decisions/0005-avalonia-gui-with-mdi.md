# ADR-0005: Avalonia GUI with classic MDI windows

Date: 2026-12-12. Status: accepted (the user's direction).

## Context

ADR-0001 planned a WPF desktop editor, which only runs on Windows; when the GUI was built it was still an empty
shell. The maintainer wanted a classic toolbar and window-in-window layout (modeled on another of the maintainer's
apps) and a GUI that also runs on Linux, so Avalonia was chosen. Avalonia has no MDI, so the MDI support was written as
its own reusable MIT package (`JayCo413.AvaloniaMdi`), first vendored with DataManager in `eng/packages/` and, since
2026-12-12, restored from nuget.org.

## Decision

- The GUI (`BluRayMakerPro9000`) is Avalonia 12, net10.0, for Windows and Linux.
- Its layout follows the AOL-style model: menu bar, a big labeled-icon toolbar in colored groups, a Go-to keyword
  bar, an MDI desktop of document windows, a status bar.
- Credentials: Windows Credential Manager on Windows, libsecret (`secret-tool`) on Linux (`PlatformSecretSource`).
- Every GUI change is tested headless; larger changes also on real Windows 11 and Ubuntu desktops
  (`tools/vm-gui-test`).

## Consequences

- The MSI ships the Avalonia app; a Linux package (.deb) is still to be made (see [ROADMAP.md](../ROADMAP.md)).
- The views are built in code without MVVM view models (a recorded deviation from the architecture guideline).
