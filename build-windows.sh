#!/bin/zsh
# Bygger Klikktest-Setup.exe for Windows (fra Mac). Versjon fra VERSION.
set -e
cd "$(dirname "$0")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
DOTNET=~/.local/share/dotnet/dotnet
VERSION=$(cat VERSION)
rm -rf windows/bin windows/obj
$DOTNET build windows/Klikktest.csproj -c Release -p:Version=$VERSION -v quiet -nologo
cp windows/bin/Release/net48/Klikktest.exe Klikktest-Setup.exe
echo "Ferdig: Klikktest-Setup.exe v$VERSION ($(du -h Klikktest-Setup.exe | cut -f1))"
