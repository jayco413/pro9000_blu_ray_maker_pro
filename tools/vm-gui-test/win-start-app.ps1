# Runs on the Windows test VM's desktop: (re)starts Blu Ray Maker Pro 9000 with its UI state file, maximized, with no
# recent items and no DOTNET_ENVIRONMENT (no database on the VM). Expects the layout of BDMAKER_VM_WINDOWS_DIR
# (README.md): this script beside app\BluRayMakerPro9000.exe; the state file is written beside it too.
param([string]$App = (Join-Path $PSScriptRoot 'app\BluRayMakerPro9000.exe'), [string]$State = (Join-Path $PSScriptRoot 'state.json'))
Add-Type -Namespace Bd -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr h, int cmd);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h);
'@
Get-Process BluRayMakerPro9000 -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-Item $State, "$env:LOCALAPPDATA\BluRayMakerPro9000\recent.json" -ErrorAction SilentlyContinue
$env:BDMAKER_UI_STATE = $State
Remove-Item Env:\DOTNET_ENVIRONMENT -ErrorAction SilentlyContinue
$p = Start-Process $App -PassThru
for ($i = 0; $i -lt 120 -and -not (Test-Path $State); $i++) { Start-Sleep -Milliseconds 250 }
Start-Sleep -Seconds 1
$p.Refresh()
[Bd.Win]::ShowWindow($p.MainWindowHandle, 3) | Out-Null
[Bd.Win]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
Start-Sleep -Seconds 1
"started $($p.Id)"
