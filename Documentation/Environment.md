# Development environment

Start with Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
The runtime alone cannot build the projects. Use a desktop session to open
the app. The tests create their own headless Avalonia windows.

## First checkout

```sh
git clone https://github.com/GregFinzer/Stingray-Password.git
cd Stingray-Password
dotnet --list-sdks
dotnet restore Stingray.Password.slnx
dotnet build Stingray.Password.slnx --configuration Release --no-restore
dotnet test Stingray.Password.slnx --configuration Release --no-build
dotnet run --project Stingray.Password.Desktop
```

Look for a 10.0 SDK in the first command's output. Restore needs access to
NuGet on the first build. Target framework and nullable settings live in
[Directory.Build.props](../Directory.Build.props). Avalonia and xUnit
versions live in the project files. Both [word lists](../WORDLISTS.md)
are embedded during the build. No database, API keys or dictionary downloads
are required to run the app.

## Platform notes

- **Linux** — Use an X11 or XWayland desktop. For missing native libraries
  on Debian or Ubuntu, check `libx11-6`, `libice6`, `libsm6`, `libfontconfig1`
  and `libfreetype6`. Packaging additionally needs curl, squashfs-tools with
  zstd and zip. See [packaging](../README.md#package-on-linux).
- **macOS** — Use the arm64 SDK on Apple silicon or x64 on Intel.
- **Windows** — Install the SDK or the .NET desktop development workload in
  Visual Studio 2026. Restart any open terminals after installing the SDK.

If the IDE cannot open the `.slnx` solution, update the IDE and check which
SDK its integrated terminal finds. See [running and testing in an IDE](IDEs.md).

## Verify a local change

Switch on **Dark mode**, set the batch size to 7, and generate a batch.
Close the window normally and run again. The theme and count should return.
The results and checker should be empty. Toggle dark mode off to verify
Office 2007 Blue. **Reset settings** restores the generator defaults and
keeps the selected theme.

For a clean first launch, close the app and move `StingrayPassword/settings.json`
out of the current user's application data folder. Typical locations are

| Platform | Settings file |
| --- | --- |
| Linux | `$XDG_CONFIG_HOME/StingrayPassword/settings.json` or `~/.config/StingrayPassword/settings.json` |
| macOS | `~/Library/Application Support/StingrayPassword/settings.json` |
| Windows | `%APPDATA%\StingrayPassword\settings.json` |

The code resolves the folder with `Environment.SpecialFolder.ApplicationData`.
The unit tests use temporary files or disable persistence entirely.
