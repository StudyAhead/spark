# Load Environment Variables for SPARK Publishing
# This script loads tokens from .env file

param(
    [switch]$ShowTokens = $false
)

Write-Host "Loading SPARK Environment Variables..." -ForegroundColor Yellow

# Check if .env file exists
$envFile = ".\.env"
if (Test-Path $envFile) {
    Write-Host "Loading from .env file..." -ForegroundColor Green
    
    # Read .env file and set environment variables
    Get-Content $envFile | ForEach-Object {
        if ($_ -match '^\s*([^#][^=]*?)\s*=\s*(.*?)\s*$') {
            $name = $matches[1]
            $value = $matches[2]
            
            # Remove quotes if present
            $value = $value -replace '^["'']|["'']$', ''
            
            # Set environment variable
            [Environment]::SetEnvironmentVariable($name, $value, "Process")
            
            if ($ShowTokens) {
                Write-Host "  $name = $value" -ForegroundColor Cyan
            } else {
                $maskedValue = $value.Substring(0, [Math]::Min(8, $value.Length)) + "***"
                Write-Host "  $name = $maskedValue" -ForegroundColor Cyan
            }
        }
    }
    
    Write-Host "Environment variables loaded successfully!" -ForegroundColor Green
} else {
    Write-Host "No .env file found. Creating example..." -ForegroundColor Yellow
    
    # Copy .env.example to .env
    if (Test-Path ".\.env.example") {
        Copy-Item ".\.env.example" ".\.env"
        Write-Host ".env file created from example." -ForegroundColor Green
        Write-Host "Please edit .env file with your actual tokens." -ForegroundColor Yellow
    } else {
        Write-Host "No .env.example found either!" -ForegroundColor Red
    }
}

Write-Host "`nTo use the tokens, run: . .\load-env.ps1" -ForegroundColor Cyan
Write-Host "Then you can use: .\publish.ps1 both" -ForegroundColor Green
