#!/usr/bin/env bash
# After editing assets/levels.txt: prove every course and golden bun can still be reached, then store the new routes.
# tools/solve.sh            solves everything
# tools/solve.sh 2-1 3-1    solves only those. Append :1200 to search harder.
set -euo pipefail
cd "$(dirname "$0")/.."
build=$(mktemp -d); trap 'rm -rf "$build"' EXIT
dotnet build -c Release -r linux-x64 -p:Record=true -p:PublishAot=false -o "$build" -v q --nologo
[ $# -gt 0 ] || set -- 1-1 1-2 1-3 2-1 2-2 2-3 3-1:1100 3-2 3-3 4-1 4-2 4-3
printf '%s\n' "$@" | xargs -P4 -I{} "$build/BunRun" --solve {}
for id in "$@"; do
  id=${id%%:*}
  cp "$build/routes/$id.bin" assets/routes/
  { grep -v "^$id " assets/routes/goldens.txt || true; cat "$build/routes/$id.txt"; } | sort > "$build/goldens"
  cp "$build/goldens" assets/routes/goldens.txt
done
