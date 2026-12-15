#!/bin/zsh
# Legger ut en ny versjon på GitHub.
#   ./publish.sh "Hva er nytt"
# Lager en release med ny .dmg og Setup.exe, og appene (Mac og Windows) oppdaterer seg selv.
# Husk å øke tallet i VERSION først.
# Endrer du src/main.js (Mac) eller windows/*.cs, øk SHELL_VERSION der.
set -e
cd "$(dirname "$0")"
GH=~/.local/bin/gh
REPO=$(cat REPO); VERSION=$(cat VERSION); NOTES=${1:-"Versjon $VERSION"}
SHELL_MAC=$(grep -m1 'var SHELL_VERSION' src/main.js | grep -o '[0-9]\+')
SHELL_WIN=$(grep -m1 'const int SHELL_VERSION' windows/Program.cs | grep -o '[0-9]\+')

put() { # put <lokal fil> <sti i repo>
  local sha=$($GH api "repos/$REPO/contents/$2" --jq .sha 2>/dev/null || true)
  local args=(-X PUT "repos/$REPO/contents/$2" -f message="v$VERSION: $2" -f content="$(base64 -i "$1")")
  [[ -n "$sha" ]] && args+=(-f sha="$sha")
  $GH api "${args[@]}" --silent
}

if $GH release view "v$VERSION" --repo "$REPO" >/dev/null 2>&1; then
  echo "Release v$VERSION finnes allerede - hopper over den"
else
  ./make-dmg.sh >/dev/null
  ./build-windows.sh >/dev/null
  $GH release create "v$VERSION" Klikktest.dmg Klikktest-Setup.exe --repo "$REPO" \
    --title "Klikktest $VERSION" --notes "$NOTES

**Mac:** last ned \`Klikktest.dmg\`, åpne den og dra Klikktest til Programmer.
**Windows:** last ned \`Klikktest-Setup.exe\` og åpne den."
fi

# Kildekode (så alt ligger trygt på GitHub)
for f in icon/draw-icon.js icon/make-ico.rb src/index.html src/main.js \
         windows/Program.cs windows/MainForm.cs windows/Klikktest.csproj windows/Klikktest.ico \
         build.sh make-dmg.sh build-windows.sh publish.sh VERSION REPO README.md docs/icon.png; do put "$f" "$f"; done
# Oppdateringen appene henter
put src/index.html update/index.html
MANIFEST=$(mktemp)
print -r -- "{\"version\": \"$VERSION\", \"minShell\": $SHELL_MAC, \"minShellWindows\": $SHELL_WIN, \"notes\": \"$NOTES\"}" > "$MANIFEST"
put "$MANIFEST" update/manifest.json; rm -f "$MANIFEST"
echo "Publisert v$VERSION til https://github.com/$REPO"
