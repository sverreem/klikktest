#!/bin/zsh
# Lager Klikktest.dmg: åpne den og dra Klikktest over i Programmer.
set -e
cd "$(dirname "$0")"
./build.sh
STAGE=$(mktemp -d)
cp -R Klikktest.app "$STAGE/"
ln -s /Applications "$STAGE/Programmer"
rm -f Klikktest.dmg
hdiutil create -volname "Klikktest" -srcfolder "$STAGE" -ov -format UDZO Klikktest.dmg
rm -rf "$STAGE"
echo "Ferdig: Klikktest.dmg"
