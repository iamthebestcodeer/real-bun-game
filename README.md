# Bun Run

Race through a neon server room, collect coins, and cross the checkered finish before the timer runs out. The opening route, Bun, logo, HUD, and scenery are redrawn as vector art after the supplied ten-second clip. The rest of the course, scoring rules, and challenges extend what is visible in the recording.

[Download the latest release](https://github.com/iamthebestcodeer/real-bun-game/releases/latest)

## Windows x64

Run `BunRun-win-x64-setup.exe` to install for your Windows account. Open Bun Run from Start or choose the optional desktop shortcut. Remove it through Settings → Apps → Installed apps. The installer is unsigned. No .NET installation is needed.

## Browser

Extract the WebAssembly ZIP into a static website directory. To play locally, run `python3 -m http.server 8000` there and open http://localhost:8000 in a WebGL-capable browser. Click Play Bun Run to enable audio. Use a keyboard.

## Linux x64

On Debian 13 or Ubuntu 24.04 and newer, download the .deb and run the following from your download directory.

```sh
sudo apt install ./BunRun-linux-amd64.deb
```

Open Bun Run from the games menu or run `bunrun`. Use `sudo apt remove bunrun` to uninstall. Requires X11 or XWayland and OpenGL 3.3. Both desktop uninstallers leave your personal saves intact.

## Controls

| Action | Keys |
| --- | --- |
| Resume saved flag at the start | C |
| Run | Left / Right or A / D |
| Jump | Space, W or Up. Hold for more height |
| Drop through a suspended platform | Down or S plus jump |
| Pause or resume | P or Escape |
| Restart from the beginning | R |
| Run again after finishing or losing | Enter |
| Toggle narrator only | V |
| Toggle all sound | M |
| Toggle borderless fullscreen | F11 |

The timer starts on your first move. For the upper route, hold right and take off near the end of the first blue platform. Land on orange drones to bounce. A flashing exclamation point and chirp warn of a fire jet. Gold stars give ten coins and red question marks give three. Every hundred coins earns a life. Flags automatically save a snapshot of your run. The remaining time adds to your final score.

## Save data

Press C before your first move to return to the saved flag with its time, lives, score, coins and collected items. Move normally to begin a fresh run. Reaching a flag replaces the snapshot. Finishing or losing a run with a flag clears it. The best score and sound preferences persist separately. Pause to see your best score.

Desktop builds use `BunRun/save-v1.txt` under the local application data directory (normally %LOCALAPPDATA% on Windows and ~/.local/share on Linux). Browser saves use local storage for the current website. Saves stay on the device.

## Development

On Windows with Visual Studio C++ build tools, use `dotnet publish -c Release -r win-x64`. For WebAssembly install `dotnet workload install wasm-tools` and run `dotnet publish -c Release -r browser-wasm --self-contained`. The site is in `bin/Release/net10.0/browser-wasm/AppBundle`.


From the source project with the .NET 10 SDK, clang and zlib development headers, run `dotnet publish -c Release -r linux-x64 -o dist/BunRun`. Raylib-cs 8.1.0 supplies the native raylib library. Art and effects are prebuilt. Sprites are vector drawings stored at three times game size, so they stay sharp up to a 3840-pixel-wide screen. To regenerate them, run `python3 tools/art.py` with Chrome or Chromium, Pillow, NumPy, DejaVu Sans Mono and Lilita One installed.

Run `./BunRun --test` in a writable build directory for headless simulation checks. It writes route.bin next to the executable. Run `./BunRun --replay` to watch those inputs complete the level at normal speed. Both desktop installers include the tested route. Run `bunrun --replay` on Linux.

## Commentary

The narrator reacts to your first move, pickups, hazards, jumps, checkpoints and finish. Ten short lines were isolated from the supplied clip, trimmed and level-matched. Music and effects dip during speech. Press V to toggle commentary separately from the music and effects. Voice playback is offline and uses the recorded speaker. No transcription or synthesized speech is involved.

## Credits

Juhani Junkala composed **Chiptune Adventures**. Stage 1, Stage 2 and Boss Fight are the original Ogg recordings from the [May 2017 OpenGameArt release](https://opengameart.org/content/4-chiptunes-adventure). The composer released them under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), permitting copying, adaptation and redistribution, including commercial use, without required attribution. The composer's original note is included in assets/MUSIC.txt. No AI-generated music is used. Short effects are synthesized separately.

The game uses narration extracted from the supplied reference/realbun.mp4 and artwork redrawn after it. This project makes no independent license claim to the footage or its artwork. The original video is excluded from this repository. Lilita One by Juan Montoreano is used for rasterized lettering under the SIL Open Font License. DejaVu Sans Mono is used for rasterized code labels. See licenses for the font, raylib, Raylib-cs and .NET notices.
