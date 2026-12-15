#!/bin/zsh
# Bygger Klikktest.app. Versjon fra VERSION, GitHub-repo fra REPO.
set -e
cd "$(dirname "$0")"
VERSION=$(cat VERSION)
REPO=$(cat REPO 2>/dev/null || true)
rm -rf Klikktest.app
osacompile -l JavaScript -s -o Klikktest.app src/main.js
cp src/index.html Klikktest.app/Contents/Resources/
cp icon/Klikktest.icns Klikktest.app/Contents/Resources/applet.icns
rm -f Klikktest.app/Contents/Resources/Assets.car
P=Klikktest.app/Contents/Info.plist
plutil -replace CFBundleIdentifier -string "local.klikktest" $P
plutil -replace CFBundleName -string "Klikktest" $P
plutil -remove CFBundleIconName $P 2>/dev/null || true
plutil -replace CFBundleShortVersionString -string "$VERSION" $P
plutil -replace KlikktestRepo -string "$REPO" $P
codesign --force --deep -s - Klikktest.app 2>/dev/null
echo "Ferdig: Klikktest.app v$VERSION"
