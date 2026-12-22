using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
using K = Raylib_cs.KeyboardKey;
using B = Raylib_cs.GamepadButton;
partial class Game
{
    bool jump, dash, rushKey, holdJump, down, touch, padUsed, quit, visible, everything; int dir, padsDown, seed = 0; float lag;
    string toast = ""; float toastT; Vector2 lastMouse; int stick; float stickT;
    byte[] script; int scriptAt, demoAt;

    static void Main(string[] args)
    {
#if !BROWSER
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
#endif
        Level.LoadAll(File.ReadAllText("assets/levels.txt"));
        if (args.Contains("--test")) { Test(); return; }
#if RECORD
        if (args.Length > 1 && args[0] == "--solve") { foreach (var a in args.Skip(1)) Solve(a); return; }
        if (args.Length > 2 && args[0] == "--scout") { new Game { readOnly = true, seed = 7 }.Scout(args[1], args[2]); return; }
        if (args.Length > 1 && args[0] == "--trailer") { if (args.Contains("--short")) Shorten(); new Game { readOnly = true, seed = 7 }.Trailer(args[1], args.Skip(2).FirstOrDefault(a => a != "--short") ?? ""); return; }
        if (args.Length > 1 && args[0] == "--film") { new Game { readOnly = true, seed = 7 }.Film(args[1]); return; }
        if (args.Length > 1 && args[0] == "--bench") { new Game { readOnly = true, seed = 7 }.Bench(args[1..]); return; }
        if (args.Length > 1 && args[0] == "--shot") { new Game { readOnly = true, seed = 7 }.Shots(args[1..]); return; }
#endif
        var game = new Game { everything = args.Contains("--unlock"), touch = args.Contains("--touch") }; game.LoadProgress(); int at = Array.IndexOf(args, "--replay"); game.Run(at < 0 ? null : args.ElementAtOrDefault(at + 1) ?? "original");
    }
#if BROWSER
    static Game web;
    [System.Runtime.InteropServices.JavaScript.JSExport]
    public static void Tick(int width, int height, double at)
    {
        // The browser says when this frame is for, which is steadier than reading a clock.
        web.frameT = web.shown > 0 ? (float)Math.Clamp(at - web.shown, 0, .1) : 0; web.shown = at;
        bool Stale() => GetScreenWidth() != width || GetScreenHeight() != height;
        if (Stale())
        {
            SetWindowSize(width, height);
            // GLFW drops the callback when it already holds this size, leaving raylib's viewport behind.
            if (Stale()) { SetWindowSize(width, height + 1); SetWindowSize(width, height); }
        }
        web.Frame();
    }
    /// Takes in a song or backdrop that the page fetched after the game had started.
    [System.Runtime.InteropServices.JavaScript.JSExport]
    public static void Deliver(string file, byte[] data) => File.WriteAllBytes(file, data);
#endif
    // The art is stored at three times game size. Mipmaps keep it clean in smaller windows.
    static Texture2D Smooth(Texture2D texture) { GenTextureMipmaps(ref texture); SetTextureFilter(texture, TextureFilter.Trilinear); return texture; }
    /// Unpacks a picture on another thread. The browser has only one, so there it waits until Pump or Layer runs it.
#if BROWSER
    static Task<Image> Unpack(string file) => new(() => LoadImage(file));
#else
    static Task<Image> Unpack(string file) => Task.Run(() => LoadImage(file));
#endif
    static Image Ready(Task<Image> art) { if (art.Status == TaskStatus.Created) art.RunSynchronously(); return art.Result; }
    unsafe void LoadArt()
    {
        var (a, b) = (Unpack("assets/sheet.png"), Unpack("assets/world.png")); LoadPost(); visible = true;
        atlas = new() { Width = 4096, Height = 4096, Mipmaps = 1, Format = PixelFormat.UncompressedR8G8B8A8 }; atlas.Id = Rlgl.LoadTexture(null, 4096, 4096, atlas.Format, 1);
        foreach (var (art, y) in new[] { (a, 0), (b, Below) }) { var image = Ready(art); UpdateTextureRec(atlas, new Rectangle(0, y, image.Width, image.Height), image.Data); UnloadImage(image); }
        atlas = Smooth(atlas);
        // Plain shapes use a white spot of it, so they join the sprites around them in one draw call.
        SetShapesTexture(atlas, new Rectangle(Classic.Rects[43 * 4] + 52, Classic.Rects[43 * 4 + 1] + 52, 16, 16));
    }
    /// With the name of a course, plays its recorded run and quits.
    void Run(string replay)
    {
#if BROWSER
        web = this;
        InitWindow(1280, 704, "Bun Run");
#else
        SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint);
        InitWindow(1280, 704, "Bun Run"); SetWindowMinSize(640, 352);
        if (set.Fullscreen) ToggleBorderlessWindowed();
#endif
        SetExitKey(K.Null); LoadArt(); LoadAudio(); ToTitle();
        if (replay != null) { readOnly = true; Start(replay == "original" ? Level.All[^1] : Level.All.Find(l => l.Id == replay)); script = Route(replay); scriptAt = 0; }
#if !BROWSER
        while (!quit && !WindowShouldClose()) { Frame(); if (replay != null && scriptAt >= script.Length && screen == Screen.Results && resultT > 4) quit = true; }
        if (replay != null) Console.WriteLine($"Replay won={sim.won} time={sim.time:F2} deaths={sim.deaths}"); else SaveProgress();
        CloseAudio(); CloseWindow();
#endif
    }
    static byte[] Route(string id) { string f = $"assets/routes/{id}.bin"; return File.Exists(f) ? Expand(File.ReadAllBytes(f)) : []; }
    /// The title plays recorded runs of random courses behind the menu.
    void ToTitle()
    {
        string[] shows = ["1-2", "2-1", "3-2", "4-1", "1-3", "3-1"]; string id = shows[demoAt++ % shows.Length]; if (!everything && demoAt > 1) id = shows[demoAt % 2 * 4];
        screen = Screen.Title; Begin(Level.All.Find(l => l.Id == id)); cardT = 0; script = Route(id); scriptAt = 0; Go(Screen.Title);
    }

    Vector2 Pointer => ToLogical(GetMousePosition());
    Vector2 ToLogical(Vector2 p) => new((p.X - Round((GetScreenWidth() - VW * scale) / 2)) / scale, (p.Y - Round((GetScreenHeight() - VH * scale) / 2)) / scale);
    static bool Any(params ReadOnlySpan<K> keys) { foreach (var k in keys) if (IsKeyPressed(k)) return true; return false; }
    static bool Held(params ReadOnlySpan<K> keys) { foreach (var k in keys) if (IsKeyDown(k)) return true; return false; }
    static bool Pad(params ReadOnlySpan<B> buttons) { foreach (var b in buttons) if (IsGamepadButtonPressed(0, b)) return true; return false; }
    static bool PadHeld(params ReadOnlySpan<B> buttons) { foreach (var b in buttons) if (IsGamepadButtonDown(0, b)) return true; return false; }

    void Frame()
    {
        float dt = Min(frameT, .1f); if (visible) Pump();
        bool pad = IsGamepadAvailable(0); float ax = pad ? GetGamepadAxisMovement(0, GamepadAxis.LeftX) : 0, ay = pad ? GetGamepadAxisMovement(0, GamepadAxis.LeftY) : 0;
        if (pad && (Abs(ax) > .5f || Abs(ay) > .5f || GetGamepadButtonPressed() != 0)) { padUsed = true; touch = false; }
        if (GetKeyPressed() != 0) { padUsed = false; if (!holdTouch) touch = false; }
        if (Any(K.M)) { mute = !mute; if (mute) Hush(); Toast(mute ? "SOUND OFF" : "SOUND ON"); }
        if (Any(K.V)) { set.Voice = set.Voice > 0 ? 0 : 1; if (set.Voice == 0) Hush(); Toast(set.Voice > 0 ? "NARRATOR ON" : "NARRATOR OFF"); SaveProgress(); }
#if !BROWSER
        if (Any(K.F11)) { ToggleBorderlessWindowed(); set.Fullscreen = !set.Fullscreen; SaveProgress(); }
#endif
        toastT -= dt; menuT += dt; resultT += screen == Screen.Results ? dt : 0;
        bool still = iris > .35f || closing;
        if (screen == Screen.Play)
        {
            dir = Math.Sign((Held(K.Right, K.D) ? 1 : 0) - (Held(K.Left, K.A) ? 1 : 0) + (PadHeld(B.LeftFaceRight) || ax > .35f ? 1 : 0) - (PadHeld(B.LeftFaceLeft) || ax < -.35f ? 1 : 0));
            jump |= Any(K.Space, K.Up, K.W, K.Z) || Pad(B.RightFaceDown); holdJump = Held(K.Space, K.Up, K.W, K.Z) || PadHeld(B.RightFaceDown);
            dash |= Any(K.LeftShift, K.RightShift, K.X, K.K) || Pad(B.RightFaceLeft, B.RightTrigger1, B.RightTrigger2); down = Held(K.Down, K.S) || PadHeld(B.LeftFaceDown, B.RightFaceRight) || ay > .6f;
            rushKey |= Any(K.E, K.C, K.Enter) || Pad(B.RightFaceUp, B.LeftTrigger1, B.LeftTrigger2);
            Touches();
            if (!closing && iris < .3f)
            {
                if (Any(K.Escape, K.P) || Pad(B.MiddleRight) || touchPause || !IsWindowFocused() && sim.started && !sim.won && script == null) { touchPause = false; Hush(); Fx("back"); Go(Screen.Pause); }
                else if (Any(K.R) || Pad(B.MiddleLeft)) Cross(Again);
            }
        }
        else if (!still) Navigate(dt, ax, ay);
        Advance(dt);
        SetCursorVisible(screen != Screen.Play || touch);
        Render();
        if (todo != null) { var t = todo; todo = null; t(); }
    }
    bool holdTouch, touchPause, cursorOn = true;
    void SetCursorVisible(bool on) { if (on == cursorOn) return; cursorOn = on; if (on) ShowCursor(); else HideCursor(); }
    void Toast(string s) { toast = s; toastT = 1.4f; }
    void Touches()
    {
        int n = GetTouchPointCount(), now2 = 0; holdTouch = n > 0; if (n > 0) touch = true; var p = Pads;
        for (int i = 0; i < n; i++)
        {
            var at = ToLogical(GetTouchPosition(i)); int best = -1; float near = 1.35f;
            for (int k = 0; k < p.Length; k++) { float d = Vector2.Distance(at, new(p[k].X, p[k].Y)) / p[k].R; if (d < near) { near = d; best = k; } }
            if (best >= 0) now2 |= 1 << best;
        }
        int hit = now2 & ~padsDown; padsDown = now2; if (!touch) return;
        if (now2 != 0) { dir = dir != 0 ? dir : (now2 >> 1 & 1) - (now2 & 1); holdJump |= (now2 & 4) != 0; down |= (now2 & 16) != 0; }
        jump |= (hit & 4) != 0; dash |= (hit & 8) != 0; rushKey |= (hit & 32) != 0; touchPause = (hit & 64) != 0;
    }

    void Navigate(float dt, float ax, float ay)
    {
        int nx = (Any(K.Right, K.D) || Pad(B.LeftFaceRight) ? 1 : 0) - (Any(K.Left, K.A) || Pad(B.LeftFaceLeft) ? 1 : 0), ny = (Any(K.Down, K.S) || Pad(B.LeftFaceDown) ? 1 : 0) - (Any(K.Up, K.W) || Pad(B.LeftFaceUp) ? 1 : 0);
        int lean = Abs(ax) > .6f ? Math.Sign(ax) : Abs(ay) > .6f ? 2 * Math.Sign(ay) : 0; stickT -= dt;
        if (lean != stick || lean != 0 && stickT <= 0) { stickT = lean != stick ? .4f : .14f; stick = lean; if (Abs(lean) == 1) nx = lean; else if (lean != 0) ny = lean / 2; }
        var mouse = Pointer; bool moved = Vector2.Distance(mouse, lastMouse) > 2, click = IsMouseButtonPressed(MouseButton.Left); lastMouse = mouse; if (GetTouchPointCount() > 0) touch = true;
        if (moved || click) for (int i = 0; i < spots.Count; i++) if (CheckCollisionPointRec(mouse, spots[i])) { if (focus != i && focus >= 0) Fx("move", .6f); if (screen != Screen.Levels) focus = i; if (click && !sliders.Contains(i)) fired = i; }
        bool go = Any(K.Enter, K.Space, K.KpEnter) || Pad(B.RightFaceDown), leave = Any(K.Escape, K.Backspace) || Pad(B.RightFaceRight);
        if (screen == Screen.Levels)
        {
            if (nx != 0) Select(mapAt + nx); else if (ny != 0) { int t = mapAt / 3 * 3 + ny * 3; Select(t is >= 0 and <= 12 ? t : -1); }
            if (go) Enter(); if (Any(K.E, K.C) || Pad(B.RightFaceUp)) Cross(() => { back2 = Screen.Levels; Go(Screen.Wardrobe); });
        }
        else
        {
            if (nx != 0 && sliders.Contains(focus) || nx != 0 && screen == Screen.Settings) nudge = nx;
            else if ((nx != 0 || ny != 0) && spots.Count > 0)
            {
                var from = spots[Math.Clamp(focus, 0, spots.Count - 1)]; float fx = from.X + from.Width / 2, fy = from.Y + from.Height / 2, best = float.MaxValue; int pick = -1;
                for (int i = 0; i < spots.Count; i++)
                {
                    float dx = spots[i].X + spots[i].Width / 2 - fx, dy = spots[i].Y + spots[i].Height / 2 - fy, along = dx * nx + dy * ny, across = Abs(dx * ny) + Abs(dy * nx);
                    if (i != focus && along > 4 && along + across * 2.2f < best) { best = along + across * 2.2f; pick = i; }
                }
                // Off the end of a list wraps around.
                if (pick < 0 && ny != 0 && screen != Screen.Wardrobe) pick = ny > 0 ? 0 : spots.Count - 1;
                if (pick >= 0) { focus = pick; Fx("move"); }
            }
            if (go) { fired = focus; if (screen == Screen.Title) Fx("select"); }
        }
        if (screen == Screen.Pause && Any(K.P) || Pad(B.MiddleRight) && screen == Screen.Pause) leave = true;
        if (screen == Screen.Results && Any(K.R)) Cross(Again);
        if (leave) Back();
    }
    void Back()
    {
        switch (screen)
        {
            case Screen.Settings: Fx("back"); SaveProgress(); todo = () => Go(overlayFrom, overlayFrom == Screen.Pause ? 2 : 4); break;
            case Screen.Credits: Fx("back"); todo = () => Go(Screen.Title, 5); break;
            case Screen.Pause: todo = Resume; break;
            case Screen.Wardrobe: Cross(() => { if (back2 == Screen.Levels) { if (visible) KeepLayers(MapWorld, 1); Go(Screen.Levels); } else ToTitle(); }); break;
            case Screen.Levels: Cross(ToTitle); break;
            case Screen.Results: Cross(Leave); break;
        }
    }

    /// Moves the game on by one drawn frame. Input has already been gathered.
    void Advance(float dt)
    {
        MoveIris(dt);
        if (screen is Screen.Levels or Screen.Wardrobe) AnimateMenu(dt);
        else if (screen == Screen.Pause || screen == Screen.Settings && overlayFrom == Screen.Pause) { now += dt; }
        else
        {
            bool frozen = hold > 0; if (frozen) hold -= dt; else if (screen == Screen.Play || Demo) lag += dt * slow;
            if (screen == Screen.Play && (closing || iris > .8f)) lag = 0;
            while (lag >= Sim.Dt)
            {
                In input = script != null && (Demo || readOnly) ? scriptAt < script.Length ? In.Unpack(script[scriptAt++]) : default : new() { Dir = dir, Jump = jump, Hold = holdJump, Down = down, Dash = dash, Rush = rushKey };
                lag -= Sim.Dt; jump = dash = rushKey = false; Tick(input); if (hold > 0) { lag = 0; break; }
            }
            blend = Math.Clamp(lag / Sim.Dt, 0, 1); if (screen == Screen.Results) blend = 1;
            Animate(dt * (deathT > 1 || won > 0 && screen == Screen.Play ? Max(slow, .5f) : 1));
            if (Demo && (sim.won && won > 1 || script != null && scriptAt >= script.Length && !sim.won && script.Length > 0) && !closing) { if (screen == Screen.Title && iris <= 0) Cross(() => { int f = focus; ToTitle(); focus = f; menuT = 1; }); }
        }
        Narrate(dt); MixMusic(dt);
    }
}
