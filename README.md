# Bun Run

Bun is fast. The server room is on fire. Dash, slam and wall jump through twelve levels, two bosses and an endless chase, while the narrator loses his mind.

[Download the latest release](https://github.com/iamthebestcodeer/real-bun-game/releases/latest)

- **Four worlds**: the Server Room, node_modules, the Cloud and Production, each with its own music, scenery and hazards.
- **Two bosses**: the Legacy Bundler and SEGFAULT.
- **Combos and Bun Rush**: coins, stomps, close calls and smashed crates chain together. Fill the bolt, press Rush, and nothing can stop you for six seconds.
- **Three stars a level**: clear it, find all three golden buns, beat the target time. Race a ghost of your best run.
- **Endless**: three lives and a chase that never lets up.
- **Daily Run**: one shared route a day on one of six maps, each with a rule of its own. Hot Path speeds you up with your combo, Bounce Rate has low gravity, Bug Bash trades six bugs for a life, Tree Shaking drops a whole pile when one crate breaks, Nightly Build turns the lights out and Packet Loss gives you two dashes.
- **Wardrobe**: spend coins on hats and headbands.
- **The original**: the course from the first release, unchanged.

## Windows x64

Run `BunRun-win-x64-setup.exe` to install for your Windows account. Open Bun Run from Start or choose the optional desktop shortcut. Remove it through Settings → Apps → Installed apps. The installer is unsigned. No .NET installation is needed.

## Browser

Extract the WebAssembly ZIP into a static website directory. To play locally, run `python3 -m http.server 8000` there and open http://localhost:8000 in a WebGL-capable browser. Click Play Bun Run to enable audio. Keyboards, gamepads and touch screens all work.

## Linux x64

On Debian 13 or Ubuntu 24.04 and newer, download the .deb and run the following from your download directory.

```sh
sudo apt install ./BunRun-linux-amd64.deb
```

Open Bun Run from the games menu or run `bunrun`. Use `sudo apt remove bunrun` to uninstall. Requires X11 or XWayland and OpenGL 3.3. Both desktop uninstallers leave your saves intact.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Run | Left / Right or A / D | Stick or D-pad |
| Jump. Hold for more height | Space, W, Up or Z | A |
| Wall jump | Jump while sliding down a wall | A |
| Dash, also through bugs, crates and lasers | Shift, X or K | X, RB or RT |
| Ground slam. Jump as you land to go higher | Down or S in the air | Down or B |
| Drop through a platform | Down plus Jump | Down plus A |
| Bun Rush, when the bolt is full | E, C or Enter | Y, LB or LT |
| Pause | Escape or P | Start |
| Restart the level | R | Back |
| Narrator on or off | V | Settings |
| All sound on or off | M | Settings |
| Fullscreen | F11 | Settings |

Touch buttons appear on phones and tablets. Settings has separate volumes, captions, screen shake, glow, the ghost, the timer and an assist mode in which nothing hurts. Assist runs unlock levels but do not record best times.

## Save data

Progress saves by itself after every level. Desktop builds use `BunRun/save-v2.txt` under the local application data directory (normally %LOCALAPPDATA% on Windows and ~/.local/share on Linux). Browser saves use local storage for the current website. Saves stay on the device. The best score and sound choices from the first release are imported once, and its save file is left alone.

## Development

With the .NET 11 SDK, clang and zlib development headers, run `dotnet publish -c Release -r linux-x64 -o dist/BunRun`. On Windows with Visual Studio C++ build tools, use `-r win-x64`. For WebAssembly run `dotnet workload install wasm-tools`, then `dotnet publish Web -c Release`, which compiles the C# to WebAssembly ahead of time and takes about a minute. The site is in `Web/bin/Release/net11.0/publish/wwwroot`.

| File | What it does |
| --- | --- |
| `src/Sim.cs` | All of the game rules, 120 steps a second, with no drawing or randomness |
| `src/Level.cs`, `assets/levels.txt` | Course format and the courses themselves, drawn in plain text |
| `src/World.cs`, `src/Draw.cs` | The world, camera, particles and glow |
| `src/Menu.cs`, `src/Play.cs`, `src/Program.cs` | Menus and HUD, feedback for events, input and the main loop |
| `src/Audio.cs`, `src/Save.cs` | Music, effects and narrator, progress and ghosts |
| `src/Bot.cs`, `src/Tests.cs` | A solver that proves levels can be finished, and the tests |

`BunRun --test` runs without a window. It replays a real run of every course, boss and golden bun, checks the first release's course still finishes in exactly 5,320 steps, and tests moves and saves. `BunRun --replay` plays that original run on screen. `BunRun --unlock` opens every level. A build with `-p:Record=true` also has `--bench 1-1 4-3`, which times drawing.

After editing `assets/levels.txt`, run `tools/solve.sh` to prove everything can still be reached and store the new routes. `tools/art.py` and `tools/world.py` draw the sprites and scenery, and `tools/sound.py` makes the effects and narrator remixes. `tools/record.sh 1-3 out.mp4` films a level.

## Narrator

Fourteen short lines were isolated from the supplied clip, trimmed and level-matched. Thirteen more were cut from those same recordings by repeating, pitching and echoing them. No speech was synthesized. The narrator speaks offline, and music and effects dip while he talks.

He looks ahead for blocks, coins and trouble, and he reacts to what you do. Takes of the same sentence rest together, so he does not repeat himself, and he finishes his word before calling a checkpoint. `NARRATOR=1 dotnet run -c Release -- --test` lists what he says on every course.

## Credits

All music is by **Juhani Junkala**, from [Chiptune Adventures](https://opengameart.org/content/4-chiptunes-adventure) and the [Retro Game Music Pack](https://opengameart.org/content/5-chiptunes-action). The composer released both under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). See assets/MUSIC.txt for the track list. No AI-generated music is used. Sound effects are synthesized by `tools/sound.py`.

The game uses narration extracted from the supplied reference/realbun.mp4 and artwork redrawn after it. This project makes no independent license claim to the footage or its artwork. The original video is excluded from this repository. Lilita One by Juan Montoreano is used for rasterized lettering under the SIL Open Font License. DejaVu Sans Mono is used for rasterized code labels. See licenses for the font, raylib, Raylib-cs and .NET notices.
