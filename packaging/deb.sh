#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=${1:?Specify a release version}
dpkg --validate-version "$version"
root=$(mktemp -d)
chmod 755 "$root"
trap 'rm -rf "$root"' EXIT
app=$root/usr/lib/bunrun
install -Dm755 dist/BunRun/BunRun "$app/BunRun"
install -m644 dist/BunRun/{libraylib.so,route.bin} "$app/"
cp -r assets "$app/"
install -Dm644 packaging/bunrun.desktop "$root/usr/share/applications/bunrun.desktop"
install -Dm644 packaging/bunrun.png "$root/usr/share/icons/hicolor/256x256/apps/bunrun.png"
mkdir -p "$root/usr/games" "$root/usr/share/doc/bunrun" "$root/DEBIAN"
cp -r README.md licenses "$root/usr/share/doc/bunrun/"
cat >"$root/usr/games/bunrun" <<'LAUNCH'
#!/bin/sh
exec /usr/lib/bunrun/BunRun "$@"
LAUNCH
chmod 755 "$root/usr/games/bunrun"
chmod -R go-w "$root/usr"
cat >"$root/DEBIAN/control" <<CONTROL
Package: bunrun
Version: $version
Section: games
Priority: optional
Architecture: amd64
Maintainer: Bun Run <iamthebestcodeer@users.noreply.github.com>
Homepage: https://github.com/iamthebestcodeer/real-bun-game
Installed-Size: $(du -sk "$root/usr" | cut -f1)
Depends: libc6 (>= 2.38), libx11-6, libxrandr2, libxinerama1, libxcursor1, libxi6, libgl1, libasound2t64 | libasound2
Description: Side-scrolling arcade platformer
 Jump between platforms, dodge fire jets and race to the finish.
 Includes music, commentary and local checkpoint saves.
CONTROL
dpkg-deb --root-owner-group --build "$root" dist/BunRun-linux-amd64.deb
