# Stingray Password

## Pipeline Indicators
[![Pull Request](https://github.com/GregFinzer/Stingray-Password/actions/workflows/pull-request.yml/badge.svg?event=pull_request)](https://github.com/GregFinzer/Stingray-Password/actions/workflows/pull-request.yml)
[![Merge](https://github.com/GregFinzer/Stingray-Password/actions/workflows/merge.yml/badge.svg?event=pull_request)](https://github.com/GregFinzer/Stingray-Password/actions/workflows/merge.yml)

## Description
A local password generator and checker built with Avalonia, MVVM and .NET 10.
Choose a style and inclusive ranges, then select **Generate passwords**.
Use **Check** to test a masked password against the current settings. Passing
the checks means the password matches the policy. The checker does not
estimate strength or look for compromised passwords.

Use **Dark mode** to switch between the dark theme and light.
Closing the window saves the theme and valid generator options for the
next launch. Generated passwords and checker input stay out of the file.

## Screenshot
![Stingray Password Screenshot](Documentation/Images/StingrayPasswordScreenshot.png)

## Notice
* This is an AI generated project that has been prompted with architect level coding guidelines.
* XUnit tests have been written to verify the functionality
* An automated security audit has been performed.
* Manual QA has been performed.

## Documentation

- [Environment setup and first run](Documentation/Environment.md)
- [Architecture diagram and settings lifecycle](Documentation/Architecture.md)
- [Password generation call tree and debugging example](Documentation/Generation.md)
- [Run and test in VS Code, Rider and Visual Studio](Documentation/IDEs.md)

## Run

The self-contained builds in `artifacts/` include the .NET runtime.

* **Linux x64** — Run `./artifacts/Stingray-Password-x86_64.AppImage`.
  If the file lost its executable bit, use `chmod +x` on it.
  On systems without FUSE, add `--appimage-extract-and-run`.
* **Windows x64** — Extract the entire Windows archive and open
  `Stingray.Password.Desktop.exe`.
* **macOS** — Extract the arm64 archive for Apple silicon or the x64
  archive for Intel, then open Stingray Password.app. The builds are
  unsigned and have not been notarized.

## Rules

* Minimum and maximum values can be equal. Length is 1–1,024 characters.
  Generate 1–10,000 passwords per batch. Repeats are possible.
* **Popular Words** picks capitalized 3–9 letter words from a filtered
  [EFF list](WORDLISTS.md). **Readable Nonsense** builds 3–16 letter words
  with consonants, English consonant clusters, vowels and optional final
  consonants. Each candidate is checked against both embedded lists.
  The lists cannot cover every English word, name or slang term.
* Each word contributes one uppercase letter. **Unreadable** uses mixed
  ASCII letters and ignores word counts. Set both case minima to at least
  one to require both cases.
* Left and right refer to the ends of the letter sequence. Center uses
  the middle word boundary, or the middle of the letters for one word
  or Unreadable. Random places digits and symbols independently at word
  boundaries or anywhere in Unreadable. Digits precede symbols sharing a gap.
* Valid specials are punctuation or symbols represented by one UTF-16 code
  unit. With an empty list and a zero minimum, no specials are generated.
  The checker validates positions and counts after identifying the letters.
* Generation uses .NET's RandomNumberGenerator. Passwords are generated
  locally. **Clear** empties the displayed results and checker input.
  **Copy all** writes to the system clipboard, which may retain history.

## Report a problem

Use **Show Details** in the error dialog to review the Markdown report.
Remove any sensitive information before sharing it. **Copy Error Report** and
**Save Error Report** use the same report. **Report Issue on GitHub** opens
the [issue chooser](https://github.com/GregFinzer/Stingray-Password/issues/new/choose)
without sending diagnostic data. For vulnerabilities, see [SECURITY.md](SECURITY.md).

## Develop

See [CONTRIBUTING.md](CONTRIBUTING.md) and [ARCHITECTURE.md](ARCHITECTURE.md).

Install the .NET 10 SDK. From the repository root run

```sh
dotnet build
dotnet test
dotnet run --project Stingray.Password.Desktop
```

The Desktop project contains the views and view models. Core handles
generation and validation. Data loads the embedded dictionaries. Tests
contains xUnit tests for the rules and headless Avalonia window tests.

## Package on Linux

Install curl and squashfs-tools with zstd support. Run
`packaging/build-appimage.sh` for the AppImage alone. For all four builds,
install zip as well and run `packaging/build-releases.sh`.

The script verifies the SHA-256 digest of the
[AppImage type 2 runtime](https://github.com/AppImage/type2-runtime/commit/fedfad5).
If the continuous release changes, supply a local copy of the pinned runtime
via `APPIMAGE_RUNTIME` or verify the updated runtime before changing the digest.
