#requires -Version 5.1
<#
.SYNOPSIS
    Builds VZN Booster and creates Velopack packages (installer, full and delta update packages).

.DESCRIPTION
    Run from the repository root on Windows with:
      - .NET 8 SDK          https://dotnet.microsoft.com/download
      - GitHub CLI (gh)     https://cli.github.com   (only for -Upload)

    The update feed lives in a separate repository (default: vezowx/VZN-Booster-Updates).
    Installed copies of the app check that repository for new versions.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Velopack.ps1 -Version 1.6.0
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Velopack.ps1 -Version 1.6.0 -Upload -Notes "Bug fixes"

    Output: artifacts\releases\  (VZN.VznBooster-win-Setup.exe, .nupkg packages, releases.win.json)
#>
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$FeedRepository = "vezowx/VZN-Booster-Updates",
    [string]$Notes = "",
    [switch]$Upload
)

$ErrorActionPreference = "Stop"
$root     = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$project  = Join-Path $root "src\VznBooster.Desktop\VznBooster.Desktop.csproj"
$publish  = Join-Path $root "artifacts\publish"
$releases = Join-Path $root "artifacts\releases"

# packId is the install folder under %LocalAppData%. It is intentionally different from "VznBooster"
# (the app's data folder), so Velopack never touches settings, logs or backups.
$packId     = "VZN.VznBooster"
$vpkVersion = "1.2.161"   # keep in sync with the Velopack package version in the .csproj

if (-not (Test-Path $project)) { throw "Project not found. Run this script from the repository root." }

Write-Host "`n==> Running core tests..." -ForegroundColor Cyan
dotnet test (Join-Path $root "tests\VznBooster.Core.Tests\VznBooster.Core.Tests.csproj") -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "Tests failed. Publishing stopped." }

Write-Host "`n==> Publishing $Version (win-x64, self-contained)..." -ForegroundColor Cyan
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:Version=$Version -p:DebugType=none -p:DebugSymbols=false `
    -o $publish --nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }

if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) {
    Write-Host "`n==> Installing vpk $vpkVersion..." -ForegroundColor Cyan
    dotnet tool install -g vpk --version $vpkVersion
    if ($LASTEXITCODE -ne 0) { throw "Could not install vpk." }
}

Write-Host "`n==> Packing with Velopack..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force $releases | Out-Null
# Download the previous release so vpk can build a delta package.
vpk download github --repoUrl "https://github.com/$FeedRepository" --outputDir $releases
vpk pack --packId $packId --packVersion $Version --packDir $publish --outputDir $releases `
    --runtime win-x64 --mainExe VznBooster.exe --packTitle "VZN Booster" --packAuthors "VZN" `
    --icon (Join-Path $root "src\VznBooster.Desktop\VznBooster.ico")
if ($LASTEXITCODE -ne 0) { throw "vpk pack failed." }

Get-ChildItem $releases | Format-Table Name, @{ N = "MB"; E = { [math]::Round($_.Length / 1MB, 1) } }

if ($Upload) {
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw "GitHub CLI (gh) not found. Install it and run 'gh auth login'." }
    $tag = "v$Version"
    $files = Get-ChildItem $releases -File | ForEach-Object { $_.FullName }
    Write-Host "`n==> Publishing $tag to $FeedRepository..." -ForegroundColor Cyan
    $ErrorActionPreference = "Continue"
    gh release view $tag --repo $FeedRepository *> $null
    $exists = ($LASTEXITCODE -eq 0)
    $ErrorActionPreference = "Stop"
    if ($exists) {
        gh release upload $tag $files --repo $FeedRepository --clobber
    } else {
        gh release create $tag $files --repo $FeedRepository --title "VZN Booster $Version" --notes $Notes
    }
    if ($LASTEXITCODE -ne 0) { throw "Uploading the release failed." }
    Write-Host "`n==> Done. Installed copies pick up the update on their next check." -ForegroundColor Green
}
