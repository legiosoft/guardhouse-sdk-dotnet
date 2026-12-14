# Deployment Guide

This guide explains how to build, test, pack, and publish `Guardhouse.SDK` to NuGet.org.

## Prerequisites

- .NET SDK capable of building all target frameworks: `net6.0`, `net7.0`, `net8.0`, `net9.0`, and `net10.0`
  - The GitHub workflow installs SDKs `6.0.x` through `10.0.x`.
  - Locally, a current .NET 10 SDK can build this repository when the required targeting packs and package dependencies are restored.
- NuGet.org account with an API key that has `Push` permission for `Guardhouse.SDK`.
- Repository root as the working directory for all commands below.

## Release State

Before publishing `1.1.0-beta1`, verify these files are aligned:

- `src/Guardhouse.SDK.csproj`
  - `<Version>1.1.0-beta1</Version>`
  - `<PackageId>Guardhouse.SDK</PackageId>`
  - `<PackageReadmeFile>README.md</PackageReadmeFile>`
  - `<PackageLicenseExpression>Apache-2.0</PackageLicenseExpression>`
- `CHANGELOG.md`
  - Lists the changes under `Unreleased` until publication
- `README.md`
  - Contains NuGet-ready setup examples and current package capabilities
- `docs/SYSTEM_API.md`
  - Existing System API contracts remain unchanged

Build the packages from the commit that passed CI.

## Local Build Setup

Use absolute local NuGet paths on Windows. This avoids restore/build mismatches where `project.assets.json` records a relative package folder that MSBuild later resolves from each project directory.

```powershell
$repo = (Resolve-Path '.').Path
$env:DOTNET_CLI_HOME = Join-Path $repo '.dotnet-home'
$env:NUGET_PACKAGES = Join-Path $env:DOTNET_CLI_HOME '.nuget\packages'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
```

You can use the default NuGet cache instead, but keep `DOTNET_CLI_HOME` and `NUGET_PACKAGES` unset or absolute. Avoid setting either one to a relative path.

## Build

```powershell
dotnet restore .\guardhouse-sdk-dotnet.sln
dotnet build .\guardhouse-sdk-dotnet.sln -c Release --no-restore
```

## Test

Run the test suite for all target frameworks.

```powershell
dotnet test .\guardhouse-sdk-dotnet.sln -c Release --no-build -v minimal
```

If you need diagnostic output:

```powershell
dotnet test .\guardhouse-sdk-dotnet.sln -c Release --no-build --logger "console;verbosity=detailed"
```

## Pack

Create the NuGet package and symbol package:

```powershell
dotnet pack .\src\Guardhouse.SDK.csproj -c Release --no-build -o .\artifacts
```

Expected outputs:

```text
artifacts\Guardhouse.SDK.1.1.0-beta1.nupkg
artifacts\Guardhouse.SDK.1.1.0-beta1.snupkg
```

Verify the package files exist:

```powershell
Get-ChildItem .\artifacts\Guardhouse.SDK.1.1.0-beta1.nupkg, .\artifacts\Guardhouse.SDK.1.1.0-beta1.snupkg
```

## Publish To NuGet.org

Provide `NUGET_API_KEY` through your secret manager or masked interactive input.
Do not paste the key as a literal in a saved script, terminal command, or chat.
Check that NuGet does not already list `Guardhouse.SDK` version `1.1.0-beta1`.

Push the package and matching symbols package:

```powershell
if ([string]::IsNullOrWhiteSpace($env:NUGET_API_KEY)) { throw 'NUGET_API_KEY is required' }
dotnet nuget push .\artifacts\Guardhouse.SDK.1.1.0-beta1.nupkg --source https://api.nuget.org/v3/index.json --api-key $env:NUGET_API_KEY
```

The .NET CLI also pushes the matching `.snupkg` from the same directory unless `--no-symbols` is specified.

After publishing, check the package page:

- `https://www.nuget.org/packages/Guardhouse.SDK/1.1.0-beta1`

NuGet package indexing can take a few minutes.

## Git Tag

After the package is published and verified, tag the release:

```powershell
git tag -a v1.1.0-beta1 -m "Release version 1.1.0-beta1"
git push origin v1.1.0-beta1
```

## GitHub Actions

The repository currently has `.github/workflows/build.yml`.

It runs on:

- pushes to `dev`
- pull requests targeting `dev`

It performs:

- checkout
- setup .NET SDKs `6.0.x`, `7.0.x`, `8.0.x`, `9.0.x`, and `10.0.x`
- NuGet package cache
- `dotnet restore guardhouse-sdk-dotnet.sln`
- `dotnet build guardhouse-sdk-dotnet.sln --no-restore -c Release`
- `dotnet test guardhouse-sdk-dotnet.sln --no-build -c Release`
- test result artifact upload

Publish to NuGet manually after the workflow passes.

## Troubleshooting

### Restore succeeds, build cannot find packages

Use absolute local paths for `DOTNET_CLI_HOME` and `NUGET_PACKAGES`:

```powershell
$repo = (Resolve-Path '.').Path
$env:DOTNET_CLI_HOME = Join-Path $repo '.dotnet-home'
$env:NUGET_PACKAGES = Join-Path $env:DOTNET_CLI_HOME '.nuget\packages'
dotnet restore .\guardhouse-sdk-dotnet.sln
```

Then build again:

```powershell
dotnet build .\guardhouse-sdk-dotnet.sln -c Release --no-restore
```

### NuGet push returns 403 Forbidden

- Verify the API key is active.
- Verify the API key has `Push` permission.
- Verify the API key scope includes package ID `Guardhouse.SDK`.

### NuGet push returns 409 Conflict

The package version already exists on NuGet.org. Stop and verify what was
published. Do not suppress the conflict for a new release. NuGet packages are
immutable. Changed content requires a new version and a new build.

### Package validation fails

Check that the package metadata is configured and the package assets are included:

- `README.md`
- `Apache-2.0` in `<PackageLicenseExpression>`
- `icon.png`
- `docs/SYSTEM_API.md` is linked from the README

Then rebuild the package:

```powershell
dotnet pack .\src\Guardhouse.SDK.csproj -c Release -o .\artifacts
```

## Release Checklist

- [ ] `git status --short` contains only intentional release changes
- [ ] `README.md` is accurate for NuGet consumers
- [ ] `CHANGELOG.md` describes the candidate and is dated only when released
- [ ] `src/Guardhouse.SDK.csproj` version is `1.1.0-beta1`
- [ ] `dotnet build .\guardhouse-sdk-dotnet.sln -c Release --no-restore` passes
- [ ] `dotnet test .\guardhouse-sdk-dotnet.sln -c Release --no-build` passes on every supported target framework in CI
- [ ] `artifacts\Guardhouse.SDK.1.1.0-beta1.nupkg` exists
- [ ] `artifacts\Guardhouse.SDK.1.1.0-beta1.snupkg` exists
- [ ] Package is visible at `https://www.nuget.org/packages/Guardhouse.SDK/1.1.0-beta1`

## Support

- Documentation: https://guardhouse.cloud/docs/getting-started
- GitHub Issues: https://github.com/legiosoft/guardhouse-sdk-dotnet/issues
- Email: support@guardhouse.com

## Additional Resources

- NuGet documentation: https://learn.microsoft.com/nuget/
- GitHub Actions documentation: https://docs.github.com/actions
- .NET SDK documentation: https://learn.microsoft.com/dotnet/
- Semantic Versioning: https://semver.org/
