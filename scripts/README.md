# Scripts Documentation

This folder contains all build and publishing scripts for SPARK.

## 📁 Structure

```
scripts/
├── build.ps1                    # Main build script
├── publishing/
│   ├── publish-core.ps1         # Core publishing logic
│   └── validate.ps1             # Package validation
└── setup/
    └── load-env.ps1             # Environment variable loader
```

## 🔧 Main Scripts

### `build.ps1`
Builds the SPARK solution and creates NuGet package.

```powershell
# Build in Release mode (default)
.\scripts\build.ps1

# Build in Debug mode
.\scripts\build.ps1 -Configuration Debug

# Custom output path
.\scripts\build.ps1 -OutputPath "C:\MyPackages"
```

### `publishing/publish-core.ps1`
Core publishing logic supporting multiple destinations.

```powershell
# Publish to NuGet.org
.\scripts\publishing\publish-core.ps1 -ApiKey "your-key"

# Publish to GitHub Packages
.\scripts\publishing\publish-core.ps1 -GitHubToken "your-token" -PublishToGitHub

# Publish to both
.\scripts\publishing\publish-core.ps1 -ApiKey "key" -GitHubToken "token" -PublishToBoth

# Dry run
.\scripts\publishing\publish-core.ps1 -ApiKey "key" -DryRun
```

### `setup/load-env.ps1`
Loads environment variables from `.env` file.

```powershell
# Load environment variables
.\scripts\setup\load-env.ps1

# Show tokens (for debugging)
.\scripts\setup\load-env.ps1 -ShowTokens
```

## 🚀 Recommended Usage

Use the main scripts in project root instead of calling these directly:

```powershell
# Use this (recommended)
.\publish.ps1 nuget

# Instead of this
.\scripts\publishing\publish-core.ps1 -ApiKey "..."
```

The main scripts handle environment loading and provide simpler interfaces.
