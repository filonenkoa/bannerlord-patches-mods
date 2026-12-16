param(
    [string]$BannerlordDir = 'G:\Games\Mount & Blade II Bannerlord',
    [string]$Configuration = 'Release',
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$moduleName = 'ReleaseAllPrisoners157'
$dist = Join-Path $root 'dist'
$moduleDir = Join-Path $dist "Modules\$moduleName"
$binDir = Join-Path $moduleDir 'bin\Win64_Shipping_Client'
$archiveName = "Release All Prisoners (v1.5.7 Compatible)-$Version.zip"
$archivePath = Join-Path $dist $archiveName

Write-Host "Building $moduleName..." -ForegroundColor Cyan
dotnet build (Join-Path $root "$moduleName.csproj") -c $Configuration -p:BannerlordDir="$BannerlordDir" -v:minimal
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

if (Test-Path $dist) {
    Remove-Item $dist -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $binDir | Out-Null

$builtDll = Join-Path $root "bin\$Configuration\$moduleName.dll"
if (-not (Test-Path $builtDll)) {
    throw "Built DLL not found: $builtDll"
}

Copy-Item $builtDll (Join-Path $binDir "$moduleName.dll") -Force
Copy-Item (Join-Path $root 'Module\SubModule.xml') (Join-Path $moduleDir 'SubModule.xml') -Force
Copy-Item (Join-Path $root 'README.md') (Join-Path $moduleDir 'README.md') -Force

$moduleData = Join-Path $root 'Module\ModuleData'
if (Test-Path $moduleData) {
    Copy-Item $moduleData (Join-Path $moduleDir 'ModuleData') -Recurse -Force
}

# Validate the module XML and the language files before packaging.
[xml]$moduleXml = Get-Content (Join-Path $moduleDir 'SubModule.xml') -Raw
if ($moduleXml.Module.Id.value -ne $moduleName) {
    throw "SubModule.xml Id mismatch: $($moduleXml.Module.Id.value)"
}

$languageFiles = @(
    (Join-Path $moduleDir 'ModuleData\Languages\language_data.xml'),
    (Join-Path $moduleDir 'ModuleData\Languages\release_all_prisoners_strings.xml'),
    (Join-Path $moduleDir 'ModuleData\Languages\RU\language_data.xml'),
    (Join-Path $moduleDir 'ModuleData\Languages\RU\release_all_prisoners_strings.xml')
)
foreach ($languageFile in $languageFiles) {
    if (-not (Test-Path $languageFile)) {
        throw "Language file not found: $languageFile"
    }
    [xml]$null = Get-Content $languageFile -Raw
}

Compress-Archive -Path (Join-Path $dist 'Modules') -DestinationPath $archivePath -CompressionLevel Optimal -Force

Write-Host ""
Write-Host "Module folder: $moduleDir" -ForegroundColor Green
Write-Host "Vortex archive: $archivePath" -ForegroundColor Green
Write-Host "DLL SHA256: $((Get-FileHash (Join-Path $binDir "$moduleName.dll") -Algorithm SHA256).Hash)" -ForegroundColor Green
