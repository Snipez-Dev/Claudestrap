#!/bin/bash
set -e
[ $# = 2 ] || { echo "usage: bundle.sh <publish folder> <target.app>"; exit 1; }
here=$(cd "$(dirname "$0")" && pwd)
version=$(tr -d '\r\n' < "$here/../version.txt")
[ ! -e "$2" ] || { echo "$2 already exists"; exit 1; }
mkdir -p "$2/Contents/MacOS" "$2/Contents/Resources"
cp -R "$1/" "$2/Contents/MacOS/"
cp "$here/icon.icns" "$2/Contents/Resources/"
sed "s/@VERSION@/$version/g" "$here/Info.plist" > "$2/Contents/Info.plist"
chmod +x "$2/Contents/MacOS/Claudestrap"
codesign --force --deep --sign - "$2"
codesign --verify --deep --strict "$2"
