# Real-desktop GUI test on VMs (opt-in)

`gui_test.py` drives the real Blu Ray Maker Pro 9000 GUI on a test VM, with real mouse and keyboard input, and checks
the result through the UI state file the app writes when `BDMAKER_UI_STATE` is set. It complements the headless
Avalonia tests in `tests/BluRayMakerPro9000.Ui.Tests`, which run everywhere, including CI.

This test is **opt-in**: CI never runs it, nothing in the build needs a VM, and this repository contains no VM, VM
setup script, credential or key. You provide the VMs and point the test at them with the variables below.

## What you need

- A Linux test VM (Ubuntu with GNOME on Xorg, `xdotool` and ImageMagick `import` installed) and/or a Windows test VM
  under Hyper-V, both reachable with key-only SSH from the host.
- In the Linux VM, below `BDMAKER_VM_LINUX_DIR`: `app/` (the published GUI, `BluRayMakerPro9000`), `plan/disc-plan.json`
  (any disc plan with its images) and `ubuntu-unlock.sh` (from this folder).
- In the Windows VM, below `BDMAKER_VM_WINDOWS_DIR`: `app\` (the published GUI), `plan\disc-plan.json` and
  `win-start-app.ps1` (from this folder), plus a way to start that script on the interactive desktop from SSH
  (`BDMAKER_VM_WINDOWS_START`), because SSH sessions have no desktop.
- On the Windows host: Python 3 and Windows PowerShell. Input and screenshots go through the Hyper-V WMI provider
  (`hv-input.ps1`, `hv-shot.ps1`). That needs your account to be a member of the local **Hyper-V Administrators**
  group (one-time host setup); none of these scripts needs or requests an elevated shell.

## Environment variables

| Variable | Used for | Example |
|---|---|---|
| `BDMAKER_VM_SSH_KEY` | Private key for SSH (optional: the ssh default otherwise) | `%USERPROFILE%/.ssh/test_vm_ed25519` |
| `BDMAKER_VM_KNOWN_HOSTS` | known_hosts file for the VMs (optional) | `%USERPROFILE%/.ssh/known_hosts_test_vms` |
| `BDMAKER_VM_LINUX_HOST` | `user@host` of the Linux VM | `tester@ubuntu-test.local` |
| `BDMAKER_VM_LINUX_DIR` | Absolute folder in the Linux VM (layout above) | `/home/tester/bd` |
| `BDMAKER_VM_LINUX_UID` | UID of the desktop user, for its Xauthority (default `1000`) | `1000` |
| `BDMAKER_VM_WINDOWS_HOST` | `user@host` of the Windows VM | `tester@win-test.local` |
| `BDMAKER_VM_WINDOWS_DIR` | Folder in the Windows VM (layout above) | `C:\bdmaker-test` |
| `BDMAKER_VM_WINDOWS_START` | Command run over SSH that starts `win-start-app.ps1` on the desktop | `schtasks /run /tn bdmaker-gui-test` |
| `BDMAKER_VM_HYPERV_NAME` | Hyper-V name of the Windows VM (input and screenshots) | `win-test` |

Only the variables of the VM you test are needed. A missing required variable stops the test with its name.

## Running

```text
python -I tools/vm-gui-test/gui_test.py linux   [--out DIR]
python -I tools/vm-gui-test/gui_test.py windows [--out DIR]
```

Screenshots go to `DIR/shots-<vm>/` (default `./vm-gui-test-output`). The script prints `PASS`/`FAIL` per step and
exits non-zero when a step fails. The app gets no database settings, so the test also checks that the GUI degrades
gracefully (project windows explain the missing database; plan windows work).
