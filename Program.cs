using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
using K = Raylib_cs.KeyboardKey;

partial class Game
{
    const float Dt = 1f / 120;
    float takeoffX, x, y, vx, vy, camera, time, clock, coyote, buffer, freeze, toast, dust, walk, drop;
    bool grounded, face = true, paused, won, over, started, muted;
    int lives, coins, score, checkpoint, notice;
    readonly Random rand = new(23);
    struct Spark { public float X, Y, U, V, Life, Max; public int Kind; }
    readonly Spark[] sparks = new Spark[160];
    int next;
    void Burst(float px, float py, int n, int k)
    {
        for (int i = 0; i < n; i++)
        {
            float life = .24f + rand.NextSingle() * .23f;
            sparks[next++ % sparks.Length] = new() { X = px, Y = py, U = rand.Next(-160, 161), V = rand.Next(-280, -50), Life = life, Max = life, Kind = k };
        }
    }
    void Reset()
    {
        Silence(); Array.Clear(available); nextLine = duck = 0;
        started = won = over = paused = false; time = 275; clock = 0; checkpoint = -1;
        coins = 24; score = 1730; lives = 3; Array.Clear(used); Spawn();
    }
    void Spawn()
    {
        x = checkpoint < 0 ? 300 : flags[checkpoint].X; y = checkpoint < 0 ? 404 : flags[checkpoint].Y;
        takeoffX = x; camera = Max(0, x - 546); vx = vy = buffer = freeze = toast = drop = 0;
        face = grounded = true; coyote = .09f; Array.Clear(sparks);
    }
    void Hurt()
    {
        if (freeze > 0) return;
        Say(Line.Whoa); Fx(2); Burst(x, y - 35, 26, 2); freeze = .72f; lives--;
    }
    float Jet(int pos)
    {
        float phase = (clock + pos * .0017f) % 2.8f;
        return phase < 1.75f ? 0 : Sin((phase - 1.75f) * PI / 1.05f) * 195;
    }
    float Drone(Item it) => it.Y + Sin(clock * 3 + it.X * .01f) * 49;
    void Step(int dir, bool jump, bool hold, bool down)
    {
        if (paused || won || over || (!started && dir == 0 && !jump)) return;
        clock += Dt;
        for (int i = 0; i < sparks.Length; i++)
        {
            ref var s = ref sparks[i]; if (s.Life <= 0) continue;
            s.Life -= Dt; s.X += s.U * Dt; s.Y += s.V * Dt; s.V += 540 * Dt;
        }
        if (freeze > 0)
        {
            freeze -= Dt; if (freeze <= 0) { if (lives <= 0 || time <= 0) over = true; else Spawn(); }
            return;
        }

        if (!started) Say(Line.Start);
        started = true; time -= Dt; toast -= Dt; drop -= Dt;
        if (time <= 0) { Hurt(); return; }
        if (jump) buffer = .115f;
        if (grounded) coyote = .09f;
        if (dir != 0) face = dir > 0;
        vx += Math.Clamp(dir * 570 - vx, -Dt * (grounded ? 5100 : 3350), Dt * (grounded ? 5100 : 3350));
        if (buffer > 0 && coyote > 0)
        {
            if (down && grounded && floors.Exists(CanDrop)) { drop = .16f; vy = 120; }
            else { takeoffX = x; vy = -1060; Fx(0); Burst(x, y, 5, 0); }
            grounded = false; coyote = buffer = 0;
        }
        buffer -= Dt; coyote -= Dt;
        float prev = y;
        vy = Min(1280, vy + Dt * (vy < 0 && !hold ? 5100 : 2280));
        x = Math.Clamp(x + vx * Dt, 32, Finish); y += vy * Dt;
        if (y < 156) { y = 156; vy = 0; }
        bool was = grounded; grounded = false;
        if (vy >= 0) foreach (var p in floors)
            {
                if (drop > 0 && p.Kind != 0) continue;
                if (x + 21 > p.X && x - 21 < p.X + p.W && prev <= p.Y && y >= p.Y)
                {
                    grounded = true; y = p.Y; vy = 0;
                }
            }
        if (grounded)
        {
            if (!was)
            {
                Burst(x, y, 5, 0);
                if (x - takeoffX > 380 && x > 117 * 48)
                {
                    if (x - takeoffX > 540) Say(Line.Clean);
                    Say(Line.Nice);
                    Say(Line.Love);
                }
                takeoffX = x;
            }
            walk += Abs(vx) * Dt * .036f;
            if (Abs(vx) > 200 && (dust -= Dt) <= 0) { Burst(x - 25 * Sign(vx), y - 3, 1, 0); dust = .065f; }
        }
        camera += Math.Clamp(x - 546 - camera, -6, 6); camera = Math.Clamp(camera, 0, Finish - 820);
        if (y > 669) { Hurt(); return; }
        foreach (int v in vents)
        {
            if (Abs(v - x) > 750) continue;
            float phase = (clock + v * .0017f) % 2.8f;
            if (phase >= 1.12f && phase < 1.12f + Dt && Abs(v - x) < 400) Fx(5);
            if (Jet(v) > 15 && Abs(x - v) < 35 && y > 678 - Jet(v)) { Hurt(); return; }
        }
        for (int i = 0; i < items.Count; i++)
        {
            var a = items[i]; if (used[i] || Abs(a.X - x) > 45) continue;
            float cy = a.Kind == 2 ? Drone(a) : a.Y;
            if (y < cy - 17 || y > cy + 77) continue;
            if (a.Kind == 2)
            {
                if (vy < 0 || prev > cy - 4) { Hurt(); return; }
                vy = -820; grounded = false; Fx(3); Say(Line.Love); score += 250;
            }
            else
            {
                int n = a.Kind switch { 1 => 10, 3 => 3, _ => 1 };
                Say(n == 10 ? Line.Love : Line.Nice);
                score += n * 100; coins += n; Fx(n == 1 ? 1 : 4);
                if (coins >= 100) { coins -= 100; lives++; notice = 1; toast = 1.3f; }
            }
            Burst(a.X, cy, a.Kind == 0 ? 7 : 18, 1); used[i] = true;
        }
        if (checkpoint + 1 < flags.Count && x >= flags[checkpoint + 1].X)
        {
            checkpoint++; Say(Line.Flag); notice = 0; toast = 1.4f; Fx(4); Burst(x, y - 40, 22, 1);
        }
        if (x >= Finish)
        {
            won = true; Say(Line.Love); score += (int)time * 10; Fx(4); Burst(x, y - 50, 90, 1);
        }
    }
    bool CanDrop(Platform p) => p.Kind != 0 && p.Y == y && x >= p.X - 20 && x <= p.X + p.W + 20;
    Texture2D sheet, bg;
    readonly Music[] tracks = new Music[3];
    readonly Sound[] sounds = new Sound[6];
    readonly float[] volumes = [1, 0, 0];
    bool audio;
    void Fx(int n)
    {
        if (!audio || muted) return;
        SetSoundVolume(sounds[n], n == 5 ? .85f : speaking >= 0 ? .40f : .70f);
        PlaySound(sounds[n]);
    }
    void Mix(float dt)
    {
        if (!audio) return;
        UpdateCommentary(dt);
        int active = checkpoint >= 2 ? 2 : checkpoint >= 0 ? 1 : 0;
        for (int i = 0; i < 3; i++)
        {
            float goal = i == active ? 1 : 0;
            volumes[i] += Math.Clamp(goal - volumes[i], -dt * .55f, dt * .55f);
            if (volumes[i] <= 0) { if (IsMusicStreamPlaying(tracks[i])) StopMusicStream(tracks[i]); continue; }
            SetMusicVolume(tracks[i], muted ? 0 : Sqrt(volumes[i]) * (paused ? .12f : .53f - .32f * duck));
            if (!IsMusicStreamPlaying(tracks[i])) PlayMusicStream(tracks[i]);
            UpdateMusicStream(tracks[i]);
        }
    }
    static void Main(string[] args)
    {
#if !BROWSER
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
#endif
        var game = new Game(); game.Course(); game.Reset();
        if (args.Contains("--test")) { game.Test(); return; }
#if RECORD
        if (args.Contains("--record")) { game.Record(); return; }
#endif
        game.Run(args.Contains("--replay"));
    }
    double lag;
    bool jump, replay;
    byte[] route = [];
    int cursor, frames;
#if BROWSER
    static Game web;
    [System.Runtime.InteropServices.JavaScript.JSExport]
    public static void Tick(int width, int height)
    {
        bool Stale() => GetScreenWidth() != width || GetScreenHeight() != height;
        if (Stale())
        {
            SetWindowSize(width, height);
            // GLFW drops the callback when it already holds this size, leaving raylib's viewport behind.
            if (Stale()) { SetWindowSize(width, height + 1); SetWindowSize(width, height); }
        }
        web.Frame();
    }
#endif
    // The art is stored at three times game size. Mipmaps keep it clean in smaller windows.
    static Texture2D Load(string file)
    {
        var texture = LoadTexture(file);
        GenTextureMipmaps(ref texture);
        SetTextureFilter(texture, TextureFilter.Trilinear);
        return texture;
    }
    void Run(bool playback)
    {
        replay = playback;
        if (replay) route = File.ReadAllBytes("route.bin");
        else LoadProgress();
#if BROWSER
        web = this;
        InitWindow(1280, 704, "Bun Run");
#else
        SetConfigFlags(ConfigFlags.ResizableWindow);
        InitWindow(1280, 704, "Bun Run"); SetWindowMinSize(640, 352);
        HideCursor(); SetExitKey(K.Null); SetTargetFPS(120);
#endif
        sheet = Load("assets/sheet.png"); bg = Load("assets/grid.png");
        SetTextureWrap(bg, TextureWrap.Repeat);
        InitAudioDevice(); audio = IsAudioDeviceReady();
        if (audio)
        {
            reportLines = replay; LoadCommentary();
            int i = 0; foreach (string name in new[] { "start", "rush", "final" })
                tracks[i++] = LoadMusicStream($"assets/{name}.ogg");
            i = 0; foreach (string name in new[] { "jump", "coin", "hit", "bounce", "flag", "warn" })
                sounds[i++] = LoadSound($"assets/{name}.wav");
        }
#if !BROWSER
        while (!WindowShouldClose())
        {
            Frame();
            if (replay && cursor == route.Length) { Console.WriteLine($"Replay won={won} frames={frames} elapsed={GetTime()} managed={GC.GetTotalMemory(false)}"); break; }
        }
        if (audio) { Silence(); foreach (var v in voice) UnloadSound(v); foreach (var m in tracks) UnloadMusicStream(m); foreach (var s in sounds) UnloadSound(s); CloseAudioDevice(); }
        UnloadTexture(sheet); UnloadTexture(bg); CloseWindow();
#endif
    }

    void Frame()
    {
        bool oldMuted = muted, oldVoice = commentary;
        float dt = Min(GetFrameTime(), .1f);
        if (IsKeyPressed(K.M)) { muted = !muted; if (muted) Silence(); }
        if (IsKeyPressed(K.V)) { commentary = !commentary; voiceHint = 1.5f; if (!commentary) Silence(); }
#if !BROWSER
        if (IsKeyPressed(K.F11)) ToggleBorderlessWindowed();
#endif
        if (IsKeyPressed(K.R) || (won || over) && IsKeyPressed(K.Enter)) Reset();
        if (!replay && !started && checkpoint < 0 && !paused && IsKeyPressed(K.C)) ContinueRun();
        int previousFlag = checkpoint;
        if (!won && !over && (IsKeyPressed(K.P) || IsKeyPressed(K.Escape))) paused = !paused;
        if (!replay && !IsWindowFocused() && started && !won && !over) paused = true;
        if (paused) Silence();
        int dir = (IsKeyDown(K.Right) || IsKeyDown(K.D) ? 1 : 0) - (IsKeyDown(K.Left) || IsKeyDown(K.A) ? 1 : 0);
        jump |= IsKeyPressed(K.Space) || IsKeyPressed(K.Up) || IsKeyPressed(K.W);
        bool hold = IsKeyDown(K.Space) || IsKeyDown(K.Up) || IsKeyDown(K.W);
        lag += dt;
        while (lag >= Dt) { if (cursor < route.Length) Input(this, route[cursor++]); else Step(dir, jump, hold, IsKeyDown(K.Down) || IsKeyDown(K.S)); jump = false; lag -= Dt; }
        if (!replay) StoreProgress(oldMuted != muted || oldVoice != commentary, previousFlag);
        Mix(dt); Render(); frames++;
    }
}
