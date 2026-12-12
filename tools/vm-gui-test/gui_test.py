"""Opt-in real-desktop GUI test of Blu Ray Maker Pro 9000 on test VMs you provide (never run by CI).

Runs the same steps on an Ubuntu VM (input through xdotool over SSH) and a Windows VM (input injected by Hyper-V from
the host, see hv-input.ps1). The app writes its windows and named controls to the file named by BDMAKER_UI_STATE;
every step aims input from that file and checks the result there.

    python -I tools/vm-gui-test/gui_test.py linux|windows [--out DIR]

Everything about the VMs comes from environment variables (see README.md in this folder): BDMAKER_VM_SSH_KEY,
BDMAKER_VM_KNOWN_HOSTS, BDMAKER_VM_LINUX_HOST, BDMAKER_VM_LINUX_DIR, BDMAKER_VM_WINDOWS_HOST, BDMAKER_VM_WINDOWS_DIR,
BDMAKER_VM_WINDOWS_START, BDMAKER_VM_HYPERV_NAME. The app and a disc plan must already be in the VM. No database
settings are given to the app, so it also checks that the GUI degrades gracefully: project windows explain, plan
windows work.
"""
import argparse
import json
import os
import subprocess
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))


def setting(name, default=None):
    """Returns an environment setting, or the default; stops with a clear message when a required one is missing."""
    value = os.environ.get(name, "").strip()
    if value:
        return value
    if default is None:
        sys.exit(f"{name} is not set (see tools/vm-gui-test/README.md)")
    return default


def ssh_options():
    """The ssh/scp options: key-only, non-interactive, with the optional key and known_hosts file."""
    options = ["-o", "BatchMode=yes", "-o", "ConnectTimeout=10", "-o", "LogLevel=ERROR"]
    key = setting("BDMAKER_VM_SSH_KEY", "")
    if key:
        options = ["-i", key] + options
    known_hosts = setting("BDMAKER_VM_KNOWN_HOSTS", "")
    if known_hosts:
        options += ["-o", f"UserKnownHostsFile={known_hosts}"]
    return options


def run(args, check=True):
    result = subprocess.run(args, capture_output=True, text=True)
    if check and result.returncode != 0:
        raise RuntimeError(f"{args[0]} failed ({result.returncode}): {result.stderr.strip() or result.stdout.strip()}")
    return result.stdout


class Linux:
    name = "linux"
    state_file = "/tmp/bdmaker-state.json"

    def __init__(self):
        self.host = setting("BDMAKER_VM_LINUX_HOST")
        self.dir = setting("BDMAKER_VM_LINUX_DIR")
        self.plan = f"{self.dir}/plan/disc-plan.json"
        self.app = f"{self.dir}/app/BluRayMakerPro9000"
        uid = setting("BDMAKER_VM_LINUX_UID", "1000")
        self.xauthority = f"/run/user/{uid}/gdm/Xauthority"
        self.env = f"export DISPLAY=:0 XAUTHORITY={self.xauthority};"

    def ssh(self, command, check=True):
        return run(["ssh"] + ssh_options() + [self.host, command], check)

    def start(self):
        self.ssh(f"bash {self.dir}/ubuntu-unlock.sh >/dev/null 2>&1; true")
        self.ssh(f"pkill -f '^{self.app}'; rm -f {self.state_file} ~/.local/share/BluRayMakerPro9000/recent.json; sleep 1;"
                 f"{self.env} systemd-run --user --unit=bdmaker-gui --collect -E DISPLAY=:0 -E XAUTHORITY={self.xauthority}"
                 f" -E BDMAKER_UI_STATE={self.state_file} {self.app} >/dev/null 2>&1", check=False)

    def after_start(self):
        self.ssh(f"{self.env} W=$(xdotool search --onlyvisible --name 'Blu Ray Maker Pro 9000' | tail -1);"
                 " xdotool windowactivate --sync $W; xdotool windowsize $W 100% 100%; xdotool windowmove $W 0 0", check=False)

    def state(self):
        return json.loads(self.ssh(f"cat {self.state_file}"))

    def click(self, x, y, double=False):
        self.ssh(f"{self.env} xdotool mousemove {x} {y} sleep 0.15 click {'--repeat 2 --delay 80 ' if double else ''}1")

    def type_text(self, text):
        self.ssh(f"{self.env} xdotool type --delay 20 '{text}'")

    def key(self, combo):
        self.ssh(f"{self.env} xdotool key --clearmodifiers {combo}")

    def screenshot(self, out):
        self.ssh(f"{self.env} import -window root /tmp/bdmaker-shot.png")
        run(["scp", "-q"] + ssh_options() + [f"{self.host}:/tmp/bdmaker-shot.png", out])

    def stop(self):
        self.ssh(f"pkill -f '^{self.app}'", check=False)
        return self.ssh("journalctl --user -u bdmaker-gui --no-pager -q 2>/dev/null | grep -i -E 'exception|unhandled' | grep -v -i 'opengl' | head -5", check=False)


class Windows:
    name = "windows"
    keys = {"Return": 13, "ctrl+Tab": (17, 9), "ctrl+F4": (17, 115)}

    def __init__(self):
        self.host = setting("BDMAKER_VM_WINDOWS_HOST")
        self.dir = setting("BDMAKER_VM_WINDOWS_DIR").rstrip("\\")
        self.plan = f"{self.dir}\\plan\\disc-plan.json"
        self.state_file = f"{self.dir}\\state.json"
        self.hyperv_name = setting("BDMAKER_VM_HYPERV_NAME")
        # The command (run over SSH) that starts win-start-app.ps1 on the VM's interactive desktop; SSH sessions have
        # no desktop, so the VM setup must provide a way, for example a scheduled task.
        self.start_command = setting("BDMAKER_VM_WINDOWS_START")

    def ssh(self, command, check=True):
        return run(["ssh"] + ssh_options() + [self.host, command], check)

    def hv(self, steps):
        run(["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", os.path.join(HERE, "hv-input.ps1"), "-Vm", self.hyperv_name, "-Steps", steps])

    def start(self):
        self.ssh(self.start_command)

    def after_start(self):
        pass

    def state(self):
        return json.loads(self.ssh(f"Get-Content {self.state_file} -Raw"))

    def click(self, x, y, double=False):
        self.hv(f"move:{x},{y};wait:150;click" + (";wait:80;click" if double else ""))

    def type_text(self, text):
        self.hv(f"text:{text}")

    def key(self, combo):
        code = self.keys[combo]
        self.hv(f"key:{code}" if isinstance(code, int) else f"combo:{code[0]}+{code[1]}")

    def screenshot(self, out):
        run(["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", os.path.join(HERE, "hv-shot.ps1"), "-Vm", self.hyperv_name, "-Out", out])

    def stop(self):
        self.ssh("Get-Process BluRayMakerPro9000 -EA SilentlyContinue | Stop-Process -Force", check=False)
        return self.ssh(r"Get-WinEvent -FilterHashtable @{LogName='Application'; ProviderName='.NET Runtime'; StartTime=(Get-Date).AddMinutes(-15)} -EA SilentlyContinue | Select-Object -First 3 -ExpandProperty Message", check=False)


class Test:
    def __init__(self, vm, out):
        self.vm, self.out, self.fails, self.s = vm, out, 0, {}
        os.makedirs(out, exist_ok=True)

    def refresh(self, wait=1.0):
        time.sleep(wait)
        for _ in range(10):
            try:
                self.s = self.vm.state()
                return self.s
            except (RuntimeError, json.JSONDecodeError):
                time.sleep(0.5)
        raise RuntimeError("no UI state")

    def check(self, name, ok, detail=""):
        print(f"{'PASS' if ok else 'FAIL'} {name}{f' ({detail})' if detail else ''}", flush=True)
        if not ok:
            self.fails += 1

    def window(self, prefix):
        return next((w for w in self.s["windows"] if (w["key"] or "").startswith(prefix)), None)

    def active(self):
        return next((w for w in self.s["windows"] if w["active"]), None)

    def control(self, name, window_prefix=None):
        controls = self.window(window_prefix)["controls"] if window_prefix else self.s["controls"]
        return controls.get(name)

    @staticmethod
    def center(rect):
        return rect[0] + rect[2] // 2, rect[1] + rect[3] // 2

    def click_control(self, name, window_prefix=None):
        c = self.control(name, window_prefix)
        if c is None:
            self.check(f"control {name} is on screen", False)
            return False
        self.vm.click(*self.center(c["rect"]))
        return True

    def shot(self, name):
        self.vm.screenshot(os.path.join(self.out, f"{name}.png"))

    def run(self):
        vm = self.vm
        vm.start()
        for _ in range(60):
            try:
                if any(w["key"] == "welcome" for w in vm.state()["windows"]):
                    break
            except (RuntimeError, json.JSONDecodeError):
                pass
            time.sleep(1)
        vm.after_start()
        self.refresh(2)
        self.shot("01-start")
        self.check("starts with the Welcome window", self.window("welcome") is not None)
        self.check("status says the settings did not load (no database configured)", "Settings not loaded" in self.s["status"], self.s["status"][:90])
        self.check("toolbar is on screen", all(self.control(n) for n in ["ToolProjects", "ToolPreview", "ToolDoctor", "KeywordBox"]))

        # Go to bar: type the plan path, press Enter.
        self.click_control("KeywordBox")
        vm.type_text(vm.plan)
        vm.key("Return")
        self.refresh(4)
        preview = self.window("preview:")
        self.check("typing a plan path in the Go to bar opens its preview", preview is not None and preview["active"])
        self.check("the Go to bar is cleared", (self.control("KeywordBox") or {}).get("text") in ("", None))
        self.check("status bar knows the current plan", (self.s.get("currentPlan") or "").endswith("disc-plan.json"))
        if preview is None:
            return
        where = lambda: (self.control("PreviewWhere", "preview:") or {}).get("text") or ""
        start = where()
        self.check("preview starts on the main menu", "main" in start, start)
        self.shot("02-preview")

        self.click_control("RemoteRight", "preview:")
        self.refresh()
        moved = where()
        self.check("remote Right moves the selection", moved != start and "main" in moved, moved)
        self.click_control("RemoteOk", "preview:")
        self.refresh(1.5)
        opened = where()
        self.check("remote OK activates the button", opened != moved, opened)
        self.shot("03-after-ok")
        self.click_control("RemoteTopMenu", "preview:")
        self.refresh()
        self.check("Top Menu returns to the main menu", "main" in where(), where())

        # Toolbar windows.
        self.click_control("ToolValidate")
        self.refresh(3)
        check = self.window("check:")
        summary = (self.control("CheckSummary", "check:") or {}).get("text") if check else None
        self.check("Check opens and checks the plan", check is not None and summary not in (None, "", "Checking..."), summary or "")
        self.click_control("ToolDoctor")
        self.refresh(3)
        doctor = (self.control("DoctorSummary", "doctor") or {}).get("text") if self.window("doctor") else None
        self.check("Doctor explains the missing settings", doctor is not None and "did not load" in doctor, doctor or "")
        self.click_control("ToolProjects")
        self.refresh(2)
        message = (self.control("ProjectsMessage", "projects") or {}).get("text") if self.window("projects") else None
        self.check("Projects explains it cannot reach the database", message is not None and "Could not list" in message, (message or "")[:90])
        self.shot("04-windows")

        # Window handling.
        count = len(self.s["windows"])
        before = self.active()["key"]
        vm.key("ctrl+Tab")
        self.refresh()
        self.check("Ctrl+Tab switches windows", self.active() is not None and self.active()["key"] != before)
        vm.key("ctrl+F4")
        self.refresh()
        self.check("Ctrl+F4 closes the active window", len(self.s["windows"]) == count - 1)
        target = self.active()
        tb = target["titleBarScreen"]
        vm.click(tb[0] + tb[2] // 3, tb[1] + tb[3] // 2, double=True)
        self.refresh()
        now = next((w for w in self.s["windows"] if w["key"] == target["key"]), None)
        self.check(f"double-clicking the title of {target['key']} maximizes it", now is not None and now["state"] == "Maximized")
        self.shot("05-maximized")
        errors = vm.stop()
        self.check("no unhandled exceptions logged", not errors.strip(), errors.strip()[:200])
        print(f"failures: {self.fails}")
        return self.fails


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("vm", choices=["linux", "windows"])
    parser.add_argument("--out", default=os.path.join(os.getcwd(), "vm-gui-test-output"))
    args = parser.parse_args()
    vm = Linux() if args.vm == "linux" else Windows()
    sys.exit(1 if Test(vm, os.path.join(args.out, f"shots-{vm.name}")).run() else 0)


if __name__ == "__main__":
    main()
