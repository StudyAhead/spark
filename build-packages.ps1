# Build and Pack SPARK NuGet Package
# This script builds the solution and creates the main SPARK NuGet package

param(
    [string]$Configuration = "Release",
    [string]$OutputPath = ".\nupkg",
    [switch]$SkipBuild = $false
)

Write-Host "🔥 Building SPARK NuGet Package..." -ForegroundColor Yellow
Write-Host "Configuration: $Configuration" -ForegroundColor Cyan
Write-Host "Output Path: $OutputPath" -ForegroundColor Cyan

# Create output directory if it doesn't exist
if (!(Test-Path $OutputPath)) {
    New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
    Write-Host "Created output directory: $OutputPath" -ForegroundColor Green
}

# Clean previous packages
Write-Host "`n🧹 Cleaning previous packages..." -ForegroundColor Yellow
Remove-Item "$OutputPath\*.nupkg" -Force -ErrorAction SilentlyContinue
Remove-Item "$OutputPath\*.snupkg" -Force -ErrorAction SilentlyContinue

try {
    # Restore packages
    Write-Host "`n📦 Restoring NuGet packages..." -ForegroundColor Yellow
    dotnet restore SPARK.sln
    if ($LASTEXITCODE -ne 0) { throw "Package restore failed" }

    # Build solution
    if (!$SkipBuild) {
        Write-Host "`n🔨 Building solution..." -ForegroundColor Yellow
        dotnet build SPARK.sln --configuration $Configuration --no-restore
        if ($LASTEXITCODE -ne 0) { throw "Build failed" }
    }

    # Pack main Spark package (includes Spark.Core internally)
    Write-Host "`n📦 Packing Spark package..." -ForegroundColor Yellow
    dotnet pack "Spark.Libraries\Spark.Libraries.csproj" --configuration $Configuration --no-build --output $OutputPath
    if ($LASTEXITCODE -ne 0) { throw "Spark package creation failed" }

    # List created packages
    Write-Host "`n✅ Package created successfully!" -ForegroundColor Green
    Write-Host "`nCreated package:" -ForegroundColor Cyan
    Get-ChildItem $OutputPath -Filter "*.nupkg" | ForEach-Object {
        $size = [math]::Round($_.Length / 1KB, 2)
        Write-Host "  📦 $($_.Name) ($size KB)" -ForegroundColor White
    }
    
    Get-ChildItem $OutputPath -Filter "*.snupkg" | ForEach-Object {
        $size = [math]::Round($_.Length / 1KB, 2)
        Write-Host "  🔍 $($_.Name) ($size KB)" -ForegroundColor Gray
    }

    Write-Host "`n🎉 Build and pack completed successfully!" -ForegroundColor Green
    Write-Host "Package is available in: $OutputPath" -ForegroundColor Cyan
    Write-Host "`nTo install: dotnet add package Spark" -ForegroundColor Cyan
}
catch {
    Write-Host "`n❌ Error: $_" -ForegroundColor Red
    exit 1
}
