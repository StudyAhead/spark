# 📦 SPARK NuGet Package Publishing Guide

This guide walks you through the process of building and publishing the SPARK package to NuGet.org.

## 🛠️ Prerequisites

1. **.NET 8 SDK** - Ensure you have .NET 8 SDK installed
2. **NuGet Account** - Create an account at [nuget.org](https://www.nuget.org)
3. **API Key** - Generate an API key from your NuGet account settings

## 🔑 Getting Your NuGet API Key

1. Go to [nuget.org](https://www.nuget.org) and sign in
2. Click on your username → **API Keys**
3. Click **Create** to generate a new API key
4. Set the following:
   - **Key Name**: SPARK Publishing
   - **Expiration**: Choose appropriate duration
   - **Scopes**: Select **Push new packages and package versions**
   - **Glob Pattern**: `Spark` (for security)
5. Copy the generated API key (you won't see it again!)

## 🏗️ Building Package

### Option 1: Using PowerShell Script (Recommended)

```powershell
# Build package in Release configuration
.\build-packages.ps1

# Build in Debug configuration
.\build-packages.ps1 -Configuration Debug

# Build and output to custom directory
.\build-packages.ps1 -OutputPath "C:\MyPackages"

# Skip build step (if already built)
.\build-packages.ps1 -SkipBuild
```

### Option 2: Manual Build

```bash
# Restore dependencies
dotnet restore SPARK.sln

# Build solution
dotnet build SPARK.sln --configuration Release

# Pack main Spark package (includes Spark.Core internally)
dotnet pack Spark.Libraries/Spark.Libraries.csproj --configuration Release --output ./nupkg
```

## 🚀 Publishing Package

### Option 1: Using PowerShell Script (Recommended)

```powershell
# Publish package to NuGet.org only
.\publish-packages.ps1 -ApiKey "your-api-key-here"

# Publish to GitHub Packages only
.\publish-packages.ps1 -GitHubToken "your-github-token" -PublishToGitHub

# Publish to BOTH NuGet.org and GitHub Packages
.\publish-packages.ps1 -ApiKey "your-api-key" -GitHubToken "your-github-token" -PublishToBoth

# Dry run (test without actually publishing)
.\publish-packages.ps1 -ApiKey "your-api-key-here" -DryRun

# Publish to custom NuGet source
.\publish-packages.ps1 -ApiKey "your-api-key-here" -Source "https://custom-nuget-feed.com"
```

### Option 2: Automated with GitHub Actions

Push a version tag to automatically publish to both locations:

```bash
# Create and push a version tag
git tag v1.0.0
git push origin v1.0.0

# Or trigger manually from GitHub Actions tab
```

### Option 3: Manual Publishing

```bash
# Publish to NuGet.org
dotnet nuget push "./nupkg/Spark.1.0.0.nupkg" --api-key YOUR_API_KEY --source https://api.nuget.org/v3/index.json

# Publish to GitHub Packages
dotnet nuget push "./nupkg/Spark.1.0.0.nupkg" --api-key YOUR_GITHUB_TOKEN --source https://nuget.pkg.github.com/StudyAhead/index.json
```

## 📋 Pre-Publishing Checklist

- [ ] **Version Numbers**: Ensure version number is correctly set in `Spark.Libraries.csproj`
- [ ] **Release Notes**: Update `PackageReleaseNotes` in project file
- [ ] **CHANGELOG**: Update `CHANGELOG.md` with new version details
- [ ] **Documentation**: Ensure README.md is up to date
- [ ] **Testing**: Run tests to ensure package works correctly
- [ ] **Dependencies**: Verify all package dependencies are correct
- [ ] **License**: Ensure LICENSE file is present and correct

## 🔄 Version Management

### Semantic Versioning
SPARK follows [Semantic Versioning](https://semver.org/):
- **MAJOR** (1.x.x): Breaking changes
- **MINOR** (x.1.x): New features (backward compatible)
- **PATCH** (x.x.1): Bug fixes (backward compatible)

### Updating Version
1. Update version in `Spark.Libraries\Spark.Libraries.csproj`:
   ```xml
   <Version>1.1.0</Version>
   <AssemblyVersion>1.1.0.0</AssemblyVersion>
   <FileVersion>1.1.0.0</FileVersion>
   <PackageVersion>1.1.0</PackageVersion>
   ```
2. Update `PackageReleaseNotes` with new features/fixes
3. Update `CHANGELOG.md` with detailed changes

## 🏷️ Package Tags and Metadata

Current package tags help users discover your package:
- **Spark**: `microservices`, `dotnet`, `csharp`, `rabbitmq`, `redis`, `mongodb`, `postgresql`, `jwt`, `swagger`, `toolkit`, `starter`

## 📊 Monitoring Package Status

After publishing:
1. **Verification**: Package appears at https://www.nuget.org/packages/Spark
2. **Download Stats**: Monitor download statistics on NuGet.org
3. **Issues**: Monitor GitHub issues for user feedback
4. **Dependencies**: Check for security vulnerabilities in dependencies

## 🛡️ Security Considerations

- **API Key Security**: Never commit API keys to version control
- **Package Signing**: Consider signing packages for production use
- **Dependency Scanning**: Regularly scan dependencies for vulnerabilities
- **Access Control**: Use scoped API keys with minimal required permissions

## 🔧 Troubleshooting

### Common Issues

**Build Errors**:
```bash
# Clean solution and rebuild
dotnet clean SPARK.sln
dotnet restore SPARK.sln
dotnet build SPARK.sln --configuration Release
```

**Package Already Exists**:
- Increment version number in `Spark.Libraries.csproj`
- NuGet doesn't allow overwriting existing versions

**Authentication Errors**:
- Verify API key is correct and not expired
- Check API key permissions and scope

**Upload Timeouts**:
- Check internet connection
- Try uploading package individually
- Reduce package size if possible

## 📚 Additional Resources

- [NuGet Package Creation Guide](https://docs.microsoft.com/en-us/nuget/create-packages/)
- [Semantic Versioning](https://semver.org/)
- [NuGet API Key Management](https://docs.microsoft.com/en-us/nuget/nuget-org/scoped-api-keys)
- [Package Signing](https://docs.microsoft.com/en-us/nuget/create-packages/sign-a-package)
