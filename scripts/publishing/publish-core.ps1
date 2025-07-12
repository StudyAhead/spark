# Publish SPARK NuGet Package to NuGet.org and/or GitHub Packages
# This script publishes the main SPARK package to multiple sources

param(
    [string]$ApiKey,
    [string]$GitHubToken,
    [string]$Source = "https://api.nuget.org/v3/index.json",
    [string]$PackagePath = ".\nupkg",
    [switch]$DryRun = $false,
    [switch]$PublishToGitHub = $false,
    [switch]$PublishToBoth = $false
)

Write-Host "Publishing SPARK NuGet Package..." -ForegroundColor Yellow

# Set flags based on parameters
if ($PublishToBoth) {
    $PublishToGitHub = $true
}

# Check for required parameters
if (!$ApiKey -and !$PublishToGitHub) {
    Write-Host "Error: API Key is required for NuGet.org publishing." -ForegroundColor Red
    Write-Host "Usage Examples:" -ForegroundColor Cyan
    Write-Host "  .\publish-packages.ps1 -ApiKey 'your-api-key'" -ForegroundColor Cyan
    Write-Host "  .\publish-packages.ps1 -GitHubToken 'your-token' -PublishToGitHub" -ForegroundColor Cyan
    Write-Host "  .\publish-packages.ps1 -ApiKey 'api-key' -GitHubToken 'token' -PublishToBoth" -ForegroundColor Cyan
    exit 1
}

if ($PublishToGitHub -and !$GitHubToken) {
    Write-Host "Error: GitHub Token is required for GitHub Packages publishing." -ForegroundColor Red
    Write-Host "Get your token from: https://github.com/settings/tokens" -ForegroundColor Cyan
    exit 1
}

# Check if packages exist
if (!(Test-Path $PackagePath)) {
    Write-Host "❌ Error: Package directory not found: $PackagePath" -ForegroundColor Red
    Write-Host "Run .\scripts\build.ps1 first to create the package." -ForegroundColor Cyan
    exit 1
}

$packages = Get-ChildItem "$PackagePath\SparkToolkit.*.nupkg" | Where-Object { $_.Name -notlike "*.symbols.nupkg" }

if ($packages.Count -eq 0) {
    Write-Host "❌ Error: No SPARK package found in $PackagePath" -ForegroundColor Red
    Write-Host "Run .\scripts\build.ps1 first to create the package." -ForegroundColor Cyan
    exit 1
}

Write-Host "Found packages to publish:" -ForegroundColor Cyan
$packages | ForEach-Object {
    Write-Host "  Package: $($_.Name)" -ForegroundColor White
}

Write-Host "`nTargets:" -ForegroundColor Cyan
if ($ApiKey) { Write-Host "  - NuGet.org" -ForegroundColor Green }
if ($PublishToGitHub) { Write-Host "  - GitHub Packages" -ForegroundColor Green }

if ($DryRun) {
    Write-Host "`nDRY RUN MODE - No packages will be published" -ForegroundColor Yellow
    Write-Host "Remove -DryRun parameter to actually publish the packages." -ForegroundColor Cyan
    exit 0
}

# Confirm publication
Write-Host "`nWARNING: You are about to publish the SPARK package!" -ForegroundColor Yellow
Write-Host "This action cannot be undone. Published packages cannot be deleted." -ForegroundColor Red
$confirm = Read-Host "Do you want to continue? (y/N)"

if ($confirm -ne "y" -and $confirm -ne "Y") {
    Write-Host "Publication cancelled." -ForegroundColor Yellow
    exit 0
}

try {
    Write-Host "`nPublishing packages..." -ForegroundColor Yellow
    
    foreach ($package in $packages) {
        # Publish to NuGet.org
        if ($ApiKey) {
            Write-Host "`nPublishing $($package.Name) to NuGet.org..." -ForegroundColor Cyan
            dotnet nuget push $package.FullName --api-key $ApiKey --source $Source --skip-duplicate
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "✅ $($package.Name) published to NuGet.org successfully!" -ForegroundColor Green
            } else {
                Write-Host "❌ Failed to publish $($package.Name) to NuGet.org" -ForegroundColor Red
                throw "NuGet.org publication failed"
            }
        }
        
        # Publish to GitHub Packages
        if ($PublishToGitHub -and $GitHubToken) {
            Write-Host "`nPublishing $($package.Name) to GitHub Packages..." -ForegroundColor Cyan
            $githubSource = "https://nuget.pkg.github.com/StudyAhead/index.json"
            dotnet nuget push $package.FullName --api-key $GitHubToken --source $githubSource --skip-duplicate
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "✅ $($package.Name) published to GitHub Packages successfully!" -ForegroundColor Green
            } else {
                Write-Host "❌ Failed to publish $($package.Name) to GitHub Packages" -ForegroundColor Red
                throw "GitHub Packages publication failed"
            }
        }
    }

    Write-Host "`nSPARK package published successfully!" -ForegroundColor Green
    
    if ($ApiKey) {
        Write-Host "`nNuGet.org:" -ForegroundColor Cyan
        Write-Host "  Check status: https://www.nuget.org/packages/SparkToolkit" -ForegroundColor Cyan
        Write-Host "  Install: dotnet add package SparkToolkit" -ForegroundColor Green
    }
    
    if ($PublishToGitHub) {
        Write-Host "`nGitHub Packages:" -ForegroundColor Cyan
        Write-Host "  Check status: https://github.com/StudyAhead/spark/packages" -ForegroundColor Cyan
        Write-Host "  Requires authentication to install" -ForegroundColor Yellow
    }
}
catch {
    Write-Host "`nError during publication: $_" -ForegroundColor Red
    exit 1
}
