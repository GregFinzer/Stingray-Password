#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ "${1:-}" != --no-restore ]]; then
    dotnet restore -p:BuildReleases=true
fi
packaging/build-appimage.sh --no-restore
work=$(mktemp -d "$PWD/artifacts/release.XXXXXXXX")
trap 'rm -rf "$work"' EXIT
for target in win-x64 osx-arm64 osx-x64; do
    root="$work/$target"
    output="$root/Stingray Password"
    if [[ "$target" == osx-* ]]; then
        contents="$output.app/Contents"
        output="$contents/MacOS"
        mkdir -p "$output"
        cp packaging/Info.plist "$contents/"
    fi

    dotnet publish Stingray.Password.Desktop --no-restore -c Release \
        -r "$target" --self-contained -p:DebugType=None -m:1 -o "$output"
    if [[ "$target" == osx-* ]]; then
        chmod +x "$output/Stingray.Password.Desktop"
    fi
    archive="Stingray-Password-$target.zip"
    (cd "$root" && zip -qr "$work/$archive" .)
    mv "$work/$archive" artifacts/
done
