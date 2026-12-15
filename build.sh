#!/bin/zsh
# Bygger Klikktest.app. Versjon fra VERSION, GitHub-repo fra REPO.
set -e
cd "$(dirname "$0")"
VERSION=$(cat VERSION)
REPO=$(cat REPO 2>/dev/null || true)
rm -rf Klikktest.app
osacompile -l JavaScript -s -o Klikktest.app src/main.js
cp src/index.html Klikktest.app/Contents/Resources/
P=Klikktest.app/Contents/Info.plist
plutil -replace CFBundleIdentifier -string "local.klikktest" $P
plutil -replace CFBundleName -string "Klikktest" $P
plutil -replace CFBundleShortVersionString -string "$VERSION" $P
plutil -replace KlikktestRepo -string "$REPO" $P
codesign --force --deep -s - Klikktest.app 2>/dev/null
echo "Ferdig: Klikktest.app v$VERSION"
