# Bun Run reveal

A 19.58-second, 1280 × 720, 60 fps FFrames edit. Run these commands from this directory with Rust and the [FFrames build dependencies](https://fframes.studio) installed.

```sh
cargo run --release -- strip -n 16 --width 360
cargo run --release -- audio analyze
mkdir -p ../dist
cargo run --release -- render -o ../dist/Bun-Run-Itch.mp4
```

The Rust timeline lives in src/lib.rs. The first shot uses the supplied video. The gameplay shots use the clean 60 fps replay. The on-screen keys read the original inputs at 120 Hz from src/inputs.bin. The ending time is 5,320 simulation ticks divided by 120. Caption timings in media/run.vtt use the uncut replay clock.

The source videos are local. For a fresh checkout, copy reference/realbun.mp4 to media/clip.mp4 and dist/Bun-Run-full-60fps.mp4 to media/run.mp4. The input video and recorded narration come from the supplied reference. Music is from Juhani Junkala’s Chiptune Adventures (CC0). The fonts are Lilita One and DM Mono under the SIL Open Font License.
