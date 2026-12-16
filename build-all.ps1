param(
    [string]$BannerlordDir = 'G:\Games\Mount & Blade II Bannerlord',
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$projects = @('CompanionRespec157', 'WarSailsCrashFix', 'NativeBattleGuard', 'SmithingEssentialsAllItems', 'CharacterRenamer157', 'NavalBallistaOperator157', 'ItemCultureTooltip157', 'ItemMountedTooltip157', 'ReleaseAllPrisoners157', 'RBMLedgerSaveFix157')

foreach ($project in $projects) {
    Write-Host ""
    Write-Host "=== $project ===" -ForegroundColor Cyan
    & (Join-Path $root "$project\build.ps1") -BannerlordDir $BannerlordDir -Configuration $Configuration
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed for $project with exit code $LASTEXITCODE"
    }
}

Write-Host ""
Write-Host "All projects built." -ForegroundColor Green
