# Publish SPARK NuGet Package to NuGet.org
# This script publishes the main SPARK package to NuGet.org

param(
    [string]$ApiKey,
    [string]$Source = "https://api.nuget.org/v3/index.json",
    [string]$PackagePath = ".\nupkg",
    [switch]$DryRun = $false
)

Write-Host "🚀 Publishing SPARK NuGet Package..." -ForegroundColor Yellow

# Check for API key
if ([string]::IsNullOrWhiteSpace($ApiKey)) {
    Write-Host "❌ Error: API Key is required." -ForegroundColor Red
    Write-Host "Usage: .\publish-packages.ps1 -ApiKey 'your-api-key'" -ForegroundColor Cyan
    Write-Host "Get your API key from: https://www.nuget.org/account/apikeys" -ForegroundColor Cyan
    exit 1
}

# Check if packages exist
if (!(Test-Path $PackagePath)) {
    Write-Host "❌ Error: Package directory not found: $PackagePath" -ForegroundColor Red
    Write-Host "Run .\build-packages.ps1 first to create the package." -ForegroundColor Cyan
    exit 1
}

$packages = Get-ChildItem "$PackagePath\Spark.*.nupkg" | Where-Object { $_.Name -notlike "*.symbols.nupkg" }

if ($packages.Count -eq 0) {
    Write-Host "❌ Error: No SPARK package found in $PackagePath" -ForegroundColor Red
    Write-Host "Run .\build-packages.ps1 first to create the package." -ForegroundColor Cyan
    exit 1
}

Write-Host "Found package to publish:" -ForegroundColor Cyan
$packages | ForEach-Object {
    Write-Host "  📦 $($_.Name)" -ForegroundColor White
}

if ($DryRun) {
    Write-Host "`n🔍 DRY RUN MODE - No package will be published" -ForegroundColor Yellow
    Write-Host "Remove -DryRun parameter to actually publish the package." -ForegroundColor Cyan
    exit 0
}

# Confirm publication
Write-Host "`n⚠️  WARNING: You are about to publish the SPARK package to NuGet.org!" -ForegroundColor Yellow
Write-Host "This action cannot be undone. Published packages cannot be deleted." -ForegroundColor Red
$confirm = Read-Host "Do you want to continue? (y/N)"

if ($confirm -ne "y" -and $confirm -ne "Y") {
    Write-Host "❌ Publication cancelled." -ForegroundColor Yellow
    exit 0
}

try {
    Write-Host "`n🚀 Publishing package..." -ForegroundColor Yellow
    
    foreach ($package in $packages) {
        Write-Host "`nPublishing $($package.Name)..." -ForegroundColor Cyan
        
        dotnet nuget push $package.FullName --api-key $ApiKey --source $Source --skip-duplicate
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✅ $($package.Name) published successfully!" -ForegroundColor Green
        } else {
            Write-Host "❌ Failed to publish $($package.Name)" -ForegroundColor Red
            throw "Package publication failed"
        }
    }

    Write-Host "`n🎉 SPARK package published successfully!" -ForegroundColor Green
    Write-Host "`nYour package should be available on NuGet.org within a few minutes." -ForegroundColor Cyan
    Write-Host "Check status at: https://www.nuget.org/packages/Spark" -ForegroundColor Cyan
    Write-Host "`nInstallation command: dotnet add package Spark" -ForegroundColor Green
}
catch {
    Write-Host "`n❌ Error during publication: $_" -ForegroundColor Red
    exit 1
}
