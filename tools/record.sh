#!/usr/bin/env bash
# Re-render the tested route with the current art: tools/record.sh OUTPUT.mp4 AUDIO_SOURCE.mp4
# The replay is deterministic, so an earlier recording's narration and music still line up.
# Needs a display (or a private virtual one), FFmpeg and the .NET 10 SDK.
set -euo pipefail
out=$(realpath "$1"); audio=$(realpath "$2")
cd "$(dirname "$0")/.."
build=$(mktemp -d); trap 'rm -rf "$build"' EXIT
dotnet publish -c Release -r linux-x64 -p:Record=true -p:PublishAot=false -o "$build" -v q
cp tools/regression.bin "$build/route.bin"
"$build/BunRun" --record | ffmpeg -loglevel error -y -f rawvideo -pix_fmt rgba -s 1920x1056 -r 60 -i - -i "$audio" \
  -map 0:v -map 1:a -c:a copy -vf vflip,scale=out_color_matrix=bt709:out_range=tv \
  -c:v libx264 -preset veryfast -crf 12 -pix_fmt yuv420p -color_primaries bt709 -color_trc bt709 -colorspace bt709 "$out"
