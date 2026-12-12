<#
.SYNOPSIS
    Packs a BDMV disc folder into a UDF 2.50 image with the Windows IMAPI2 file system image builder.

.DESCRIPTION
    Windows only (IMAPI2FS ships with Windows; no elevation needed). mkudffs (udftools 2.3) only offers UDF 2.50 for
    write-once media types, and Linux mounts such images read-only (VAT), so the "format, loop-mount, copy" route
    cannot fill a 2.50 image. IMAPI2FS builds UDF 2.50 images directly from a folder tree (BD-ROM media defaults).
    The source folder must contain BDMV\index.bdmv. The destination is overwritten.

.PARAMETER VolumeName
    The disc's volume label. When omitted it is derived from the source folder name: upper case, characters other
    than A-Z, 0-9 and _ replaced by _, at most 32 characters (BDMAKER_DISC if nothing is left).

.EXAMPLE
    pwsh -File make-udf-iso.ps1 -Source D:\discs\my_disc -Destination D:\discs\my_disc.iso -VolumeName MY_DISC
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Source,
    [Parameter(Mandatory)] [string] $Destination,
    [string] $VolumeName
)

$ErrorActionPreference = 'Stop'

if (-not ('IsoStreamWriter' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

public static class IsoStreamWriter
{
    public static long Write(object comStream, string path, int blockSize, long totalBlocks)
    {
        IStream stream = (IStream)comStream;
        byte[] buffer = new byte[blockSize * 64];
        IntPtr readPtr = Marshal.AllocHGlobal(sizeof(int));
        long written = 0;
        try
        {
            using (FileStream output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            {
                long remaining = totalBlocks * blockSize;
                while (remaining > 0)
                {
                    int want = (int)Math.Min(buffer.Length, remaining);
                    stream.Read(buffer, want, readPtr);
                    int got = Marshal.ReadInt32(readPtr);
                    if (got <= 0) break;
                    output.Write(buffer, 0, got);
                    remaining -= got;
                    written += got;
                }
            }
        }
        finally
        {
            Marshal.FreeHGlobal(readPtr);
        }
        return written;
    }
}
'@
}

if (-not (Test-Path -LiteralPath $Source -PathType Container)) { throw "Source folder not found: $Source" }
if (-not (Test-Path -LiteralPath (Join-Path $Source 'BDMV\index.bdmv'))) { throw "No BDMV\index.bdmv under $Source" }
if (Test-Path -LiteralPath $Destination) { Remove-Item -LiteralPath $Destination -Force }

if ([string]::IsNullOrWhiteSpace($VolumeName)) {
    $leaf = Split-Path -Leaf (Resolve-Path -LiteralPath $Source).Path.TrimEnd('\', '/')
    $VolumeName = ($leaf.ToUpperInvariant() -replace '[^A-Z0-9_]', '_').Trim('_')
    if ($VolumeName.Length -gt 32) { $VolumeName = $VolumeName.Substring(0, 32) }
    if (-not $VolumeName) { $VolumeName = 'BDMAKER_DISC' }
}

$image = New-Object -ComObject IMAPI2FS.MsftFileSystemImage
$image.ChooseImageDefaultsForMediaType(0x12)  # IMAPI_MEDIA_TYPE_BDROM
$image.FileSystemsToCreate = 4                # FsiFileSystemUDF only (no ISO 9660 / Joliet bridge)
$image.UDFRevision = 0x250
$image.VolumeName = $VolumeName
$image.FreeMediaBlocks = 0                    # no capacity limit: size follows the content
$image.Root.AddTree((Resolve-Path -LiteralPath $Source).Path, $false)

$result = $image.CreateResultImage()
$bytes = [IsoStreamWriter]::Write($result.ImageStream, $Destination, $result.BlockSize, $result.TotalBlocks)
[pscustomobject]@{
    Image       = $Destination
    VolumeName  = $VolumeName
    UdfRevision = ('0x{0:X}' -f $image.UDFRevision)
    BlockSize   = $result.BlockSize
    Blocks      = $result.TotalBlocks
    Bytes       = $bytes
}
