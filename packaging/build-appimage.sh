#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p artifacts
work=$(mktemp -d "$PWD/artifacts/build.XXXXXXXX")
trap 'rm -rf "$work"' EXIT
app="$work/AppDir"
runtime="${APPIMAGE_RUNTIME:-$work/runtime}"
checksum=617aa77314d57c8b8e4fae9c3f0b35af7b30d5529cb69e98f64f92510ed98a46
if [[ ! -f "$runtime" ]]; then
    curl -fsSL https://github.com/AppImage/type2-runtime/releases/download/continuous/runtime-x86_64 -o "$work/runtime"
    runtime="$work/runtime"
fi
echo "$checksum  $runtime" | sha256sum --check
dotnet publish Stingray.Password.Desktop -c Release -r linux-x64 --self-contained \
    -p:DebugType=None -m:1 -o "$app" "$@"
cp packaging/stingray-password.desktop "$app/"
cp Stingray.Password.Desktop/Icon.png "$app/stingray-password.png"
ln -s stingray-password.png "$app/.DirIcon"
ln -s Stingray.Password.Desktop "$app/AppRun"
image="$work/Stingray-Password-x86_64.AppImage"
mksquashfs "$app" "$image" -offset "$(stat -c %s "$runtime")" \
    -comp zstd -noappend -all-root -no-progress
dd if="$runtime" of="$image" conv=notrunc status=none
chmod +x "$image"
mv "$image" artifacts/
