# Developing BGFX Pinball Gizzard -Puke Edition

This page is for working on the code. If you just want to play, start with the [README](README.md) and the guides in [docs](docs).

## What you need

- Windows
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A Visual Pinball X installation and a headset with an OpenXR runtime only if you want to test actual table play in VR.

No Godot editor, separate frontend or headset is needed to build the manager or run its smoke tests.

## Build and run

Build the solution:

```powershell
dotnet build "VR Table Manager.slnx"
```

Run the desktop app:

```powershell
dotnet run --project VrTableManager
```

Run all smoke tests:

```powershell
dotnet test SmokeTest
```

Run one test class or tests matching a name:

```powershell
dotnet test SmokeTest --filter "FullyQualifiedName~PupPackTests"
```

The tests leave GitHub alone by default: they use the catalog the app saved (downloading it only when there's none), and checks against GitHub's API are reported as skipped unless `VRTM_LIVE=1` is set. The release script sets that variable for its test run. GitHub allows 60 unauthenticated API calls an hour per address, and the app itself needs some of those.

Checks against real VPX tables are skipped by default. Set `VRTM_TEST_TABLES_DIR` to a table folder to run them explicitly. The tests change global state, so they run one at a time.

## Projects

| Project | What it is |
| --- | --- |
| [VrTableManager](VrTableManager/VrTableManager.csproj) | The branded Avalonia desktop app: browsing, installing, setup and launching. |
| [VrTableManager.Core](VrTableManager.Core/VrTableManager.Core.csproj) | Shared models, table scanning and installation, VPX integration, ROM checks, play tracking and PINemHi support. |
| [SmokeTest](SmokeTest/SmokeTest.csproj) | xUnit smoke and integration tests. |
| [tools/IconGen](tools/IconGen/IconGen.csproj) | Makes the app icon. |

## Releasing

[`scripts/release.ps1`](scripts/release.ps1) builds a Windows x64 release:

```powershell
.\scripts\release.ps1 -Version 1.0.0 -NoPublish   # build and zip only
.\scripts\release.ps1 -Version 1.0.0              # also tag and publish the GitHub release
```

The script checks the working tree and tag, runs the smoke tests unless `-SkipTests` is set, publishes BGFX Pinball Gizzard -Puke Edition as a self-contained Windows x64 app, and creates a ZIP with a SHA-256 file. It can create a GitHub release with `gh release create`; the working tree must be clean and the commit pushed first.

Other options include `-Draft`, `-Prerelease`, `-Notes "…"`, `-NotesFile notes.md`, `-SkipTests` and `-Repo owner/name`. For GitHub authentication it uses `GITHUB_TOKEN` or `GH_TOKEN` if set, then the GitHub CLI sign-in, then Git's credential helper. The token needs `contents: write` on the repository.
