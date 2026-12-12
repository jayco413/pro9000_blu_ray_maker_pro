# Real-desktop GUI test on VMs (opt-in)

[`vm-gui-test.json`](vm-gui-test.json) drives the real Blu Ray Maker Pro 9000 GUI on a Windows 11 and an Ubuntu test
VM with real mouse and keyboard input, through the shared harness
[vm-gui-test](https://github.com/jayco413/jayco413_vm_gui_test), and checks every step against the UI state file the
app writes when `BDMAKER_UI_STATE` is set. It complements the headless Avalonia tests in
`tests/BluRayMakerPro9000.Ui.Tests`, which run everywhere, including CI.

This test is **opt-in**: CI never runs it, nothing in the build needs a VM, and this repository holds no VM, host,
credential or key. The VMs and their settings belong to the machine that runs the test.

## Setup (once per computer)

1. Create the test VMs with the harness's
   [setup guide](https://github.com/jayco413/jayco413_vm_gui_test/blob/master/docs/setup.md) (one elevated host step;
   everything else, including this test, runs without elevation).
2. Point `BDMAKER_GUI_TEST_PLAN` at a disc-plan folder (`disc-plan.json` with its images), for example a plan
   written by `bdmaker` for one of your projects. It is copied into each VM; nothing in it is committed.

## Run

```powershell
python -m pip install "vm-gui-test @ git+https://github.com/jayco413/jayco413_vm_gui_test@v0.1.0"
$env:BDMAKER_GUI_TEST_PLAN = '<disc-plan folder>'
python -m vm_gui_test run tools/vm-gui-test/vm-gui-test.json [--vm ubuntu] [--no-build]
```

The harness publishes the GUI self-contained for each guest, restores each VM's clean checkpoint, copies the app and
the plan in, and starts the app maximized on the signed-in desktop with no `DOTNET_ENVIRONMENT` (so no database) and
no recent items. Screenshots and `result.json` land in `vm-gui-test-output/<vm>/`.

Checks: Welcome on start; the settings-missing status; the toolbar; the Go to bar opens a plan's preview and clears;
the status bar knows the plan; remote Right/OK/Top Menu drive the real menus; Check, Doctor and Projects explain the
missing settings; Ctrl+Tab; Ctrl+F4; double-click on a title maximizes; no unhandled exceptions logged.
