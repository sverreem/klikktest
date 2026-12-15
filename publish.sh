#!/bin/zsh
# Legger ut en ny versjon på GitHub.
#   ./publish.sh "Hva er nytt"            -> appene oppdaterer seg selv
#   ./publish.sh "Hva er nytt" --dmg      -> lager også ny .dmg (bruk når src/main.js er endret)
# Husk å øke tallet i VERSION først. Øk SHELL_VERSION i src/main.js når main.js endres.
set -e
cd "$(dirname "$0")"
GH=~/.local/bin/gh
REPO=$(cat REPO); VERSION=$(cat VERSION); NOTES=${1:-"Versjon $VERSION"}
SHELL=$(grep -m1 'var SHELL_VERSION' src/main.js | grep -o '[0-9]\+')

put() { # put <lokal fil> <sti i repo>
  local sha=$($GH api "repos/$REPO/contents/$2" --jq .sha 2>/dev/null || true)
  local args=(-X PUT "repos/$REPO/contents/$2" -f message="v$VERSION: $2" -f content="$(base64 -i "$1")")
  [[ -n "$sha" ]] && args+=(-f sha="$sha")
  $GH api "${args[@]}" --silent
}

if [[ "$2" == "--dmg" ]] || ! $GH release view --repo "$REPO" >/dev/null 2>&1; then
  ./make-dmg.sh >/dev/null
  $GH release create "v$VERSION" Klikktest.dmg --repo "$REPO" --title "Klikktest $VERSION" --notes "$NOTES"
fi

# Kildekode (så alt ligger trygt på GitHub)
for f in icon/draw-icon.js src/index.html src/main.js build.sh make-dmg.sh publish.sh VERSION REPO; do put "$f" "$f"; done
MANIFEST=$(mktemp)
# Oppdateringen appene henter
put src/index.html update/index.html
print -r -- "{\"version\": \"$VERSION\", \"minShell\": $SHELL, \"notes\": \"$NOTES\"}" > "$MANIFEST"
put "$MANIFEST" update/manifest.json; rm -f "$MANIFEST"
echo "Publisert v$VERSION til https://github.com/$REPO"
