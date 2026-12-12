# Runs on the host (Windows PowerShell 5.1): injects synthetic mouse and keyboard input into a Hyper-V VM through
# the Hyper-V WMI provider, which works with no console window attached (SendInput inside the guest does not).
# Needs membership of the local "Hyper-V Administrators" group, not an elevated shell.
# Usage: hv-input.ps1 -Vm Name -Steps 'move:x,y;down;up;click;key:VK;combo:VK+VK;text:abc;wait:ms'
param([string]$Vm = $env:BDMAKER_VM_HYPERV_NAME, [Parameter(Mandatory)][string]$Steps)
$ErrorActionPreference = 'Stop'
if (-not $Vm) { throw 'Name the Hyper-V VM with -Vm or BDMAKER_VM_HYPERV_NAME (see README.md).' }
$cs = Get-CimInstance -Namespace root\virtualization\v2 -ClassName Msvm_ComputerSystem -Filter "ElementName='$Vm'"
$mouse = Get-CimAssociatedInstance -InputObject $cs -ResultClassName Msvm_SyntheticMouse
$keyboard = Get-CimAssociatedInstance -InputObject $cs -ResultClassName Msvm_Keyboard
function Call($target, $method, $arguments) {
    $r = Invoke-CimMethod -InputObject $target -MethodName $method -Arguments $arguments
    if ($r.ReturnValue -ne 0) { throw "$method returned $($r.ReturnValue)" }
}
foreach ($step in $Steps -split ';') {
    $kind, $arg = $step -split ':', 2
    switch ($kind) {
        'move' { $x, $y = $arg -split ','; Call $mouse SetAbsolutePosition @{ HorizontalPosition = [int]$x; VerticalPosition = [int]$y } }
        'down' { Call $mouse SetButtonState @{ ButtonIndex = [uint32]1; IsDown = $true } }
        'up' { Call $mouse SetButtonState @{ ButtonIndex = [uint32]1; IsDown = $false } }
        'click' { Call $mouse ClickButton @{ ButtonIndex = [uint32]1 } }
        'key' { Call $keyboard TypeKey @{ KeyCode = [int]$arg } }
        'combo' {
            $keys = $arg -split '\+' | ForEach-Object { [int]$_ }
            foreach ($k in $keys[0..($keys.Count - 2)]) { Call $keyboard PressKey @{ KeyCode = $k } }
            Call $keyboard TypeKey @{ KeyCode = $keys[-1] }
            foreach ($k in $keys[($keys.Count - 2)..0]) { Call $keyboard ReleaseKey @{ KeyCode = $k } }
        }
        'text' { Call $keyboard TypeText @{ asciiText = $arg } }
        'wait' { Start-Sleep -Milliseconds ([int]$arg) }
    }
    Start-Sleep -Milliseconds 60
}
'ok'
