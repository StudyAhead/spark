# SPARK Package Publisher
# Simple one-command publishing for SPARK NuGet package

param(
    [Parameter(Position=0)]
    [ValidateSet("nuget", "github", "both", "test", "help")]
    [string]$Target = "nuget"
)

# Show help
if ($Target -eq "help") {
    Write-Host "SPARK Package Publisher" -ForegroundColor Yellow
    Write-Host "=======================" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Usage:" -ForegroundColor Cyan
    Write-Host "  .\publish.ps1 [target]" -ForegroundColor White
    Write-Host ""
    Write-Host "Targets:" -ForegroundColor Cyan
    Write-Host "  nuget   - Publish to NuGet.org (default)" -ForegroundColor Green
    Write-Host "  github  - Publish to GitHub Packages" -ForegroundColor Blue
    Write-Host "  both    - Publish to both locations" -ForegroundColor Magenta
    Write-Host "  test    - Dry run (no actual publishing)" -ForegroundColor Yellow
    Write-Host "  help    - Show this help" -ForegroundColor Gray
    Write-Host ""
    Write-Host "Examples:" -ForegroundColor Cyan
    Write-Host "  .\publish.ps1            # Publish to NuGet.org" -ForegroundColor White
    Write-Host "  .\publish.ps1 both       # Publish to both" -ForegroundColor White
    Write-Host "  .\publish.ps1 test       # Test run" -ForegroundColor White
    exit 0
}

Write-Host "SPARK Package Publisher" -ForegroundColor Yellow
Write-Host "=======================" -ForegroundColor Yellow
Write-Host "Target: $Target" -ForegroundColor Cyan

# Load environment variables
if (Test-Path ".\scripts\setup\load-env.ps1") {
    Write-Host "`nLoading environment..." -ForegroundColor Gray
    & ".\scripts\setup\load-env.ps1"
}

# Build package
Write-Host "`nBuilding package..." -ForegroundColor Yellow
& ".\scripts\build.ps1"

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed!" -ForegroundColor Red
    exit 1
}

# Publish based on target
Write-Host "`nPublishing..." -ForegroundColor Yellow
switch ($Target) {
    "nuget" {
        & ".\scripts\publishing\publish-core.ps1" -ApiKey $env:NUGET_API_KEY
    }
    "github" {
        & ".\scripts\publishing\publish-core.ps1" -GitHubToken $env:GITHUB_TOKEN -PublishToGitHub
    }
    "both" {
        & ".\scripts\publishing\publish-core.ps1" -ApiKey $env:NUGET_API_KEY -GitHubToken $env:GITHUB_TOKEN -PublishToBoth
    }
    "test" {
        & ".\scripts\publishing\publish-core.ps1" -ApiKey $env:NUGET_API_KEY -DryRun
    }
}

if ($LASTEXITCODE -eq 0) {
    Write-Host "`nSUCCESS! Package published to $Target" -ForegroundColor Green
} else {
    Write-Host "`nFAILED! Check errors above." -ForegroundColor Red
}
