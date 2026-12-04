param(
    [Parameter(Mandatory = $true)][string]$Src,
    [Parameter(Mandatory = $true)][string]$Dst,
    [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $Src)) {
    throw "Source module folder not found: $Src"
}

$dllName = (Split-Path -Leaf $Dst) + '.dll'
$dllSrc = Join-Path $Src "bin\Win64_Shipping_Client\$dllName"
$dllDst = Join-Path $Dst "bin\Win64_Shipping_Client\$dllName"

if (-not (Test-Path -LiteralPath $dllSrc)) {
    throw "Built DLL not found: $dllSrc"
}

$deadline = (Get-Date).AddMinutes($TimeoutMinutes)

while ((Get-Date) -lt $deadline) {
    try {
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dllDst) | Out-Null

        Copy-Item -LiteralPath $dllSrc -Destination $dllDst -Force -ErrorAction Stop
        Copy-Item -LiteralPath (Join-Path $Src 'SubModule.xml') -Destination (Join-Path $Dst 'SubModule.xml') -Force -ErrorAction Stop
        Copy-Item -LiteralPath (Join-Path $Src 'README.md') -Destination (Join-Path $Dst 'README.md') -Force -ErrorAction Stop

        $guiSrc = Join-Path $Src 'GUI'
        if (Test-Path -LiteralPath $guiSrc) {
            $guiDst = Join-Path $Dst 'GUI'
            New-Item -ItemType Directory -Force -Path $guiDst | Out-Null
            Copy-Item -Path (Join-Path $guiSrc '*') -Destination $guiDst -Recurse -Force -ErrorAction Stop
        }

        $moduleDataSrc = Join-Path $Src 'ModuleData'
        if (Test-Path -LiteralPath $moduleDataSrc) {
            $moduleDataDst = Join-Path $Dst 'ModuleData'
            New-Item -ItemType Directory -Force -Path $moduleDataDst | Out-Null
            Copy-Item -Path (Join-Path $moduleDataSrc '*') -Destination $moduleDataDst -Recurse -Force -ErrorAction Stop
        }

        $srcHash = (Get-FileHash -LiteralPath $dllSrc -Algorithm SHA256).Hash
        $dstHash = (Get-FileHash -LiteralPath $dllDst -Algorithm SHA256).Hash

        if ($srcHash -eq $dstHash) {
            [xml]$xml = Get-Content -LiteralPath (Join-Path $Dst 'SubModule.xml') -Raw
            Write-Output ("installed {0} -> {1}`nversion {2}`nsha256 {3}" -f $dllName, $Dst, $xml.Module.Version.value, $dstHash)
            exit 0
        }
    }
    catch {
        # The game still has the DLL loaded; retry shortly.
    }

    Start-Sleep -Seconds 5
}

Write-Output 'timeout: the game still holds the module DLL'
exit 1
