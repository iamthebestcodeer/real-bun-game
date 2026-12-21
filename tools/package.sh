#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet publish -c Release -r linux-x64 -o dist/BunRun
cp -r README.md licenses dist/BunRun/
chmod 755 dist/BunRun/libraylib.so
cd dist
BunRun/BunRun --test
cmp ../tools/regression.bin BunRun/route.bin
tar --exclude='*.dbg' --exclude=icon.svg -czf BunRun-linux-x64.tar.gz BunRun
sha256sum BunRun-linux-x64.tar.gz > BunRun-linux-x64.tar.gz.sha256
