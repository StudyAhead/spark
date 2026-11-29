# SPARK Setup Script
# Initial setup for SPARK development and publishing

Write-Host "SPARK Setup" -ForegroundColor Yellow
Write-Host "===========" -ForegroundColor Yellow

Write-Host "`nThis script will help you set up SPARK for development and publishing." -ForegroundColor Cyan

# Check .NET SDK
Write-Host "`n1. Checking .NET SDK..." -ForegroundColor Green
try {
    $dotnetVersion = dotnet --version
    Write-Host "   .NET SDK: $dotnetVersion" -ForegroundColor White
} catch {
    Write-Host "   ERROR: .NET SDK not found!" -ForegroundColor Red
    Write-Host "   Please install .NET 8 SDK from: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    exit 1
}

# Setup environment file
Write-Host "`n2. Setting up environment..." -ForegroundColor Green
if (!(Test-Path ".env")) {
    if (Test-Path ".env.example") {
        Copy-Item ".env.example" ".env"
        Write-Host "   Created .env file from example" -ForegroundColor White
    } else {
        Write-Host "   Creating .env file..." -ForegroundColor White
        @"
# SPARK Publishing Environment Variables
NUGET_API_KEY=oy2at2f3te3glkr3bymaw3jd52gvlu7undkd77yroxzali
GITHUB_TOKEN=your_github_token_here
"@ | Set-Content ".env"
    }
    Write-Host "   Please edit .env file with your actual GitHub token" -ForegroundColor Yellow
} else {
    Write-Host "   .env file already exists" -ForegroundColor White
}

# GitHub token setup
Write-Host "`n3. GitHub token setup..." -ForegroundColor Green
$setupGitHub = Read-Host "   Do you want to set up GitHub token now? (y/N)"
if ($setupGitHub -eq "y" -or $setupGitHub -eq "Y") {
    Write-Host "   Get your GitHub token from: https://github.com/settings/tokens" -ForegroundColor Cyan
    Write-Host "   Required permissions: write:packages, read:packages, repo" -ForegroundColor Gray
    $token = Read-Host "   Enter your GitHub token"
    
    if (![string]::IsNullOrWhiteSpace($token)) {
        $envContent = Get-Content ".env" | ForEach-Object {
            if ($_ -match "^GITHUB_TOKEN=") {
                "GITHUB_TOKEN=$token"
            } else {
                $_
            }
        }
        $envContent | Set-Content ".env"
        Write-Host "   GitHub token saved to .env file" -ForegroundColor Green
    }
}

# Test build
Write-Host "`n4. Testing build..." -ForegroundColor Green
& ".\scripts\build.ps1" -Configuration Debug | Out-Null
if ($LASTEXITCODE -eq 0) {
    Write-Host "   Build test: SUCCESS" -ForegroundColor Green
} else {
    Write-Host "   Build test: FAILED" -ForegroundColor Red
}

Write-Host "`nSetup complete!" -ForegroundColor Green
Write-Host "`nNext steps:" -ForegroundColor Cyan
Write-Host "  1. Edit .env file with your GitHub token if needed" -ForegroundColor White
Write-Host "  2. Run: .\publish.ps1 test   # Test publishing" -ForegroundColor White
Write-Host "  3. Run: .\publish.ps1 nuget  # Publish to NuGet.org" -ForegroundColor White
Write-Host "  4. Run: .\publish.ps1 help   # See all options" -ForegroundColor White
