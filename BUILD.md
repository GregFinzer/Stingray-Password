# Build and package

Install the .NET 10 SDK on Windows, Linux or macOS. Run these commands from the repository root.

```sh
dotnet restore Stingray.Password.slnx
dotnet build Stingray.Password.slnx -c Release --no-restore
dotnet run --project Stingray.Password.Desktop -c Release --no-build
```

Build from a Git checkout for revision metadata. Debug and Release builds embed portable symbols.
A framework-dependent local publish uses `dotnet publish Stingray.Password.Desktop -c Release --self-contained false`.
Downstream packages can specify an installation type such as `-p:InstallationType=DEB`.

## Release archives

On x64 Linux install Bash, curl, squashfs-tools with zstd support and zip.
Run `packaging/build-appimage.sh` for Linux alone or `packaging/build-releases.sh` for all targets.
The scripts publish self-contained builds under `artifacts/` for Linux x64 (AppImage),
Windows x64 (ZIP), and macOS x64 and arm64 (zipped app bundles).
See [README.md](README.md#package-on-linux) for the pinned AppImage runtime.
