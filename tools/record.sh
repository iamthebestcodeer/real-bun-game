#!/usr/bin/env bash
# Render a tested run with the current art, without sound: tools/record.sh COURSE OUTPUT.mp4
# COURSE is 1-1 to 4-3 or original. Needs a display (or a private virtual one), FFmpeg and the .NET 11 SDK.
set -euo pipefail
course=$1; out=$(realpath "$2")
cd "$(dirname "$0")/.."
build=$(mktemp -d); trap 'rm -rf "$build"' EXIT
dotnet publish -c Release -r linux-x64 -p:Record=true -p:PublishAot=false -o "$build" -v q
"$build/BunRun" --film "$course" | ffmpeg -loglevel error -y -f rawvideo -pix_fmt rgba -s 1920x1056 -r 60 -i - \
  -vf vflip,scale=out_color_matrix=bt709:out_range=tv -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p \
  -color_primaries bt709 -color_trc bt709 -colorspace bt709 -movflags +faststart "$out"
