# Runs on the host (Windows PowerShell 5.1): saves a picture of a Hyper-V VM's screen without touching the guest
# (Msvm_VirtualSystemManagementService.GetVirtualSystemThumbnailImage, 16-bit RGB565).
# Needs membership of the local "Hyper-V Administrators" group, not an elevated shell.
param([string]$Vm = $env:BDMAKER_VM_HYPERV_NAME, [Parameter(Mandatory)][string]$Out, [int]$Width = 1024, [int]$Height = 768)
$ErrorActionPreference = 'Stop'
if (-not $Vm) { throw 'Name the Hyper-V VM with -Vm or BDMAKER_VM_HYPERV_NAME (see README.md).' }
Add-Type -AssemblyName System.Drawing
$service = Get-CimInstance -Namespace root\virtualization\v2 -ClassName Msvm_VirtualSystemManagementService
$settings = Get-CimInstance -Namespace root\virtualization\v2 -ClassName Msvm_VirtualSystemSettingData -Filter "ElementName='$Vm' AND VirtualSystemType='Microsoft:Hyper-V:System:Realized'"
$r = Invoke-CimMethod -InputObject $service -MethodName GetVirtualSystemThumbnailImage -Arguments @{ TargetSystem = $settings; WidthPixels = [uint16]$Width; HeightPixels = [uint16]$Height }
if ($r.ReturnValue -ne 0) { throw "GetVirtualSystemThumbnailImage returned $($r.ReturnValue)" }
$bmp = New-Object Drawing.Bitmap $Width, $Height, ([Drawing.Imaging.PixelFormat]::Format16bppRgb565)
$data = $bmp.LockBits((New-Object Drawing.Rectangle 0, 0, $Width, $Height), 'WriteOnly', $bmp.PixelFormat)
for ($y = 0; $y -lt $Height; $y++) { [Runtime.InteropServices.Marshal]::Copy($r.ImageData, $y * $Width * 2, [IntPtr]($data.Scan0.ToInt64() + $y * $data.Stride), $Width * 2) }
$bmp.UnlockBits($data)
$bmp.Save($Out, [Drawing.Imaging.ImageFormat]::Png)
"saved $Out"
