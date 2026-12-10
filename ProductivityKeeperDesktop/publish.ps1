# Builds the Angular client (production config) and the Windows app around it.
# Result: ProductivityKeeperDesktop\publish\ProductivityKeeper.exe (+ wwwroot with the site).
# Run again after changing the client: the app serves this local copy, not the server.
param(
    [switch]$SkipClient
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$client = Join-Path $root 'ProductivityKeeperClient'
$desktop = $PSScriptRoot
$out = Join-Path $desktop 'publish'

if (-not $SkipClient) {
    Write-Host '== building the client (production) ==' -ForegroundColor Cyan
    Push-Location $client
    try {
        npx ng build --configuration production
        if ($LASTEXITCODE -ne 0) { throw 'client build failed' }
    }
    finally { Pop-Location }
}

$running = Get-Process -Name 'ProductivityKeeper' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host 'ProductivityKeeper is running: close it from the tray (Вийти) and run this again.' -ForegroundColor Yellow
    exit 1
}

Write-Host '== publishing the Windows app ==' -ForegroundColor Cyan
if (Test-Path (Join-Path $out 'wwwroot')) { Remove-Item -Recurse -Force (Join-Path $out 'wwwroot') }
dotnet publish (Join-Path $desktop 'ProductivityKeeperDesktop.csproj') -c Release -r win-x64 --self-contained false -o $out
if ($LASTEXITCODE -ne 0) { throw 'desktop publish failed' }

Write-Host "Done: $(Join-Path $out 'ProductivityKeeper.exe')" -ForegroundColor Green
