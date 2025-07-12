# Pre-Publish Validation Script
# Kiểm tra configuration trước khi publish package

param(
    [switch]$ShowDetails = $false
)

Write-Host "🔍 SPARK Package Pre-Publish Validation" -ForegroundColor Yellow
Write-Host "=====================================" -ForegroundColor Yellow

$hasErrors = $false
$hasWarnings = $false

# Check project file exists
$projectFile = "Spark.Libraries\Spark.Libraries.csproj"
if (!(Test-Path $projectFile)) {
    Write-Host "❌ ERROR: Project file not found: $projectFile" -ForegroundColor Red
    $hasErrors = $true
    exit 1
}

# Read project file
[xml]$projectContent = Get-Content $projectFile

# Extract project properties
$properties = $projectContent.Project.PropertyGroup[0]

Write-Host "`n📦 Package Information:" -ForegroundColor Cyan
Write-Host "Package ID: $($properties.PackageId)" -ForegroundColor White
Write-Host "Version: $($properties.Version)" -ForegroundColor White
Write-Host "Authors: $($properties.Authors)" -ForegroundColor White
Write-Host "Company: $($properties.Company)" -ForegroundColor White

# Validation checks
Write-Host "`n🔍 Validation Results:" -ForegroundColor Cyan

# Check package ID
if ([string]::IsNullOrWhiteSpace($properties.PackageId)) {
    Write-Host "❌ ERROR: Package ID is not set" -ForegroundColor Red
    $hasErrors = $true
} else {
    Write-Host "✅ Package ID: $($properties.PackageId)" -ForegroundColor Green
}

# Check version
if ([string]::IsNullOrWhiteSpace($properties.Version)) {
    Write-Host "❌ ERROR: Version is not set" -ForegroundColor Red
    $hasErrors = $true
} else {
    Write-Host "✅ Version: $($properties.Version)" -ForegroundColor Green
}

# Check authors
if ([string]::IsNullOrWhiteSpace($properties.Authors) -or $properties.Authors -eq "Your Name") {
    Write-Host "⚠️  WARNING: Authors field needs to be updated from default" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "✅ Authors: $($properties.Authors)" -ForegroundColor Green
}

# Check repository URL
if ([string]::IsNullOrWhiteSpace($properties.RepositoryUrl) -or $properties.RepositoryUrl.Contains("your-username")) {
    Write-Host "⚠️  WARNING: Repository URL needs to be updated" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "✅ Repository URL: $($properties.RepositoryUrl)" -ForegroundColor Green
}

# Check project URL
if ([string]::IsNullOrWhiteSpace($properties.PackageProjectUrl) -or $properties.PackageProjectUrl.Contains("your-username")) {
    Write-Host "⚠️  WARNING: Project URL needs to be updated" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "✅ Project URL: $($properties.PackageProjectUrl)" -ForegroundColor Green
}

# Check description
if ([string]::IsNullOrWhiteSpace($properties.Description)) {
    Write-Host "❌ ERROR: Description is not set" -ForegroundColor Red
    $hasErrors = $true
} else {
    Write-Host "✅ Description: Present" -ForegroundColor Green
}

# Check license
if ([string]::IsNullOrWhiteSpace($properties.PackageLicenseExpression)) {
    Write-Host "⚠️  WARNING: License not specified" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "✅ License: $($properties.PackageLicenseExpression)" -ForegroundColor Green
}

# Check if LICENSE file exists
if (!(Test-Path "LICENSE")) {
    Write-Host "⚠️  WARNING: LICENSE file not found in root directory" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "✅ LICENSE file: Present" -ForegroundColor Green
}

# Check if README exists
if (!(Test-Path "README.md")) {
    Write-Host "❌ ERROR: README.md file not found" -ForegroundColor Red
    $hasErrors = $true
} else {
    Write-Host "✅ README.md: Present" -ForegroundColor Green
}

# Check if CHANGELOG exists
if (!(Test-Path "CHANGELOG.md")) {
    Write-Host "⚠️  WARNING: CHANGELOG.md file not found" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "✅ CHANGELOG.md: Present" -ForegroundColor Green
}

# Check if solution builds
Write-Host "`n🔨 Build Check:" -ForegroundColor Cyan
try {
    $buildOutput = dotnet build SPARK.sln --configuration Release --verbosity quiet 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Solution builds successfully" -ForegroundColor Green
    } else {
        Write-Host "❌ ERROR: Solution build failed" -ForegroundColor Red
        $hasErrors = $true
        if ($ShowDetails) {
            Write-Host "Build output:" -ForegroundColor Gray
            Write-Host $buildOutput -ForegroundColor Gray
        }
    }
} catch {
    Write-Host "❌ ERROR: Build check failed - $_" -ForegroundColor Red
    $hasErrors = $true
}

# Summary
Write-Host "`n📋 Summary:" -ForegroundColor Cyan
if ($hasErrors) {
    Write-Host "❌ VALIDATION FAILED - Fix errors before publishing" -ForegroundColor Red
    Write-Host "`nNext steps:" -ForegroundColor Yellow
    Write-Host "1. Fix all ERROR items above" -ForegroundColor White
    Write-Host "2. Run this script again to validate" -ForegroundColor White
    Write-Host "3. Update project configuration as needed" -ForegroundColor White
    exit 1
} elseif ($hasWarnings) {
    Write-Host "⚠️  VALIDATION PASSED WITH WARNINGS" -ForegroundColor Yellow
    Write-Host "`nRecommendations:" -ForegroundColor Yellow
    Write-Host "1. Review and fix WARNING items above" -ForegroundColor White
    Write-Host "2. Ensure your GitHub repository is set up" -ForegroundColor White
    Write-Host "3. Update author information if needed" -ForegroundColor White
    Write-Host "`nYou can proceed with building and publishing, but consider fixing warnings first." -ForegroundColor Cyan
} else {
    Write-Host "✅ VALIDATION PASSED - Ready for publishing!" -ForegroundColor Green
    Write-Host "`nNext steps:" -ForegroundColor Cyan
    Write-Host "1. Run: .\build-packages.ps1" -ForegroundColor White
    Write-Host "2. Run: .\publish-packages.ps1 -ApiKey 'your-api-key'" -ForegroundColor White
}

# Show what will be visible after publishing
if (!$hasErrors) {
    Write-Host "`n🌐 After Publishing:" -ForegroundColor Cyan
    Write-Host "Package will be available at: https://www.nuget.org/packages/$($properties.PackageId)" -ForegroundColor White
    Write-Host "Installation command: dotnet add package $($properties.PackageId)" -ForegroundColor White
    Write-Host "Source code will be linked to: $($properties.RepositoryUrl)" -ForegroundColor White
    Write-Host "Package owner: Your NuGet.org account" -ForegroundColor White
    Write-Host "Package author: $($properties.Authors)" -ForegroundColor White
}
