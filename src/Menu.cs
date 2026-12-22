using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
/// Heads-up display, menus and transitions. Coordinates are logical: VW by VH.
partial class Game
{
    enum Screen { Title, Levels, Wardrobe, Settings, Credits, Play, Pause, Results }
    Screen screen = Screen.Title, overlayFrom = Screen.Title;
    // Immediate-mode focus: drawing registers the spots, the next frame's input picks among them.
    readonly List<Rectangle> spots = [], fresh = []; readonly HashSet<int> sliders = [];
    int focus, fired = -1, nudge; Action todo;
    float iris; bool closing; Action behind; Vector2 irisAt;
    float menuT, resultT, hopT = 1, hopX, hopY, mapFlash, shopT; int mapAt, mapFrom; string shopNote = "";
    bool daily;
    bool Demo => screen is Screen.Title or Screen.Credits || screen == Screen.Settings && overlayFrom == Screen.Title;
    void Go(Screen s, int at = 0)
    {
        if (screen != s) menuT = 0;
        screen = s; focus = at; spots.Clear(); fired = -1; nudge = 0;
        if (s is Screen.Levels or Screen.Wardrobe)
        {
            Hush(); puppet ??= new Sim(Level.All[0]); sim = puppet; sim.won = false; ghost = null; camX = camY = 0; won = deathT = kick = rushMix = shakeT = 0; blend = 1; hold = 0; slow = 1;
            Array.Clear(bits); Array.Clear(popups); hopT = 1; (sim.x, sim.y) = Stand(); sim.prevX = sim.x; sim.prevY = sim.y; sim.grounded = true; sim.vx = sim.vy = 0; sim.face = true; PlaceTail();
        }
    }
    /// Closes an iris on Bun, runs the change, then opens it again.
    void Cross(Action change)
    {
        if (closing) return;
        closing = true; iris = Max(iris, .001f); behind = change; Fx("select");
    }
    void MoveIris(float dt)
    {
        irisAt = screen is Screen.Settings or Screen.Credits ? new(VW / 2, VH / 2) : new(Math.Clamp(Px - camX, 0, VW), Math.Clamp(Py - camY - 40, 0, VH));
        if (closing) { iris += dt * 3.6f; if (iris >= 1) { iris = 1; closing = false; behind?.Invoke(); behind = null; } }
        else iris = Max(0, iris - dt * 2.6f);
    }
    void Wipe()
    {
        if (iris <= 0) return; float k = 1 - iris, r = k * k * (VW * .95f);
        DrawRing(irisAt, r, 2400, 0, 360, 72, Ink); if (r > 4) DrawRing(irisAt, r - 5, r + 5, 0, 360, 72, BandColor);
    }

    string Keys(string s)
    {
        if (!s.Contains('{')) return s;
        var (a, b, c, d) = touch ? ("TAP JUMP", "TAP DASH", "TAP SLAM", "TAP RUSH") : padUsed ? ("A", "X", "DOWN", "Y") : ("SPACE", "SHIFT", "DOWN", "E");
        return s.Replace("{JUMP}", a).Replace("{DASH}", b).Replace("{DOWN}", c).Replace("{RUSH}", d);
    }
    bool Item(float x, float y, float w, float h, out bool on)
    {
        int i = fresh.Count; fresh.Add(new Rectangle(x, y, w, h)); on = i == focus;
        return i == fired;
    }
    bool Button(string text, float cx, float cy, float w, Color accent, float h = 58, float size = 31)
    {
        bool hit = Item(cx - w / 2, cy - h / 2, w, h, out bool on); float grow = on ? 1.05f + .012f * Sin(now * 7) : 1; w *= grow; h *= grow;
        Panel(cx - w / 2 + 2, cy - h / 2 + 7, w, h, new Color(8, 2, 22, 170), 22);
        Panel(cx - w / 2, cy - h / 2, w, h, on ? White : Fade(accent, .85f), 22);
        Panel(cx - w / 2 + 3, cy - h / 2 + 3, w - 6, h - 6, on ? accent : new Color(35, 14, 72, 250), 19);
        Fit(text, cx, cy + 1, size * grow, w - 30);
        return hit;
    }
    void Shade(float a) => Box(-2, -2, VW + 4, VH + 4, new Color(12, 3, 30, (int)(255 * a)));

    void Interface()
    {
        fresh.Clear(); sliders.Clear();
        switch (screen)
        {
            case Screen.Title: TitleScreen(); break;
            case Screen.Levels: MapScreen(); break;
            case Screen.Wardrobe: WardrobeScreen(); break;
            case Screen.Settings: SettingsScreen(); break;
            case Screen.Credits: CreditsScreen(); break;
            case Screen.Play: Hud(); break;
            case Screen.Pause: Hud(); PauseScreen(); break;
            case Screen.Results: ResultsScreen(); break;
        }
        if (saveFailed) Label("PROGRESS CANNOT BE SAVED ON THIS DEVICE", VW / 2, VH - 16, 16, Pink);
        if (toastT > 0) { float w = Measure(toast, 24) + 50; Panel(VW / 2 - w / 2, 112, w, 46, new Color(17, 6, 42, 235), 18); Label(toast, VW / 2, 136, 24, Blue); }
        spots.Clear(); spots.AddRange(fresh); fired = -1; nudge = 0;
        if (focus >= spots.Count) focus = Math.Max(0, spots.Count - 1);
    }

    void TitleScreen()
    {
        DrawRectangleGradientEx(new Rectangle(0, 0, VW * .62f, VH), new Color(16, 4, 40, 225), new Color(16, 4, 40, 225), new Color(16, 4, 40, 0), new Color(16, 4, 40, 0));
        float cx = Max(300, VW * .24f), k = Min(1, menuT * 2.2f), pop = 1 + .25f * Sin(k * PI) * (1 - k * .4f), w = 460 * pop;
        Sprite(36, cx - w / 2, 62 - (1 - k) * 200 + 5 * Sin(now * 1.8f), w, w * .265f, null, Sin(now * 1.1f) * 1.1f);
        bool fresh0 = !records.Values.Any(r => r.Clear); float y = 250;
        if (Button(fresh0 ? "PLAY" : "CONTINUE", cx, y, 330, Pink, 74, 42)) { if (fresh0) Cross(() => Start(Level.All[0])); else Cross(() => { mapAt = Math.Min(Level.All.Count - 2, Next()); Go(Screen.Levels); }); }
        y += 74; if (Button($"DAILY: {Level.MapOf(Today).Name}", cx, y, 290, new Color(235, 160, 20, 255), 53)) Cross(() => Endless(true));
        y += 60; if (Button("ENDLESS", cx, y, 290, new Color(255, 120, 30, 255), 53)) Cross(() => Endless(false));
        y += 60; if (Button("WARDROBE", cx, y, 290, new Color(124, 80, 235, 255), 53)) Cross(() => { back2 = Screen.Title; Go(Screen.Wardrobe); });
        y += 60; if (Button("SETTINGS", cx, y, 290, new Color(38, 120, 220, 255), 53)) { Fx("select"); overlayFrom = Screen.Title; todo = () => Go(Screen.Settings); }
        y += 60; if (Button("CREDITS", cx, y, 290, new Color(20, 150, 130, 255), 53)) { Fx("select"); todo = () => Go(Screen.Credits); }
#if !BROWSER
        y += 60; if (Button("QUIT", cx, y, 290, new Color(110, 60, 110, 255), 53)) quit = true;
#endif
        int stars = Enumerable.Range(0, 13).Sum(i => Stars(Level.All[i])); if (stars > 0) { Star(VW - 128, 38, 19, Gold); Left($"{stars}/39", VW - 102, 39, 28); }
    }
    Screen back2 = Screen.Title;

    // Map
    static readonly string[] WorldName = ["THE SERVER ROOM", "NODE_MODULES", "THE CLOUD", "PRODUCTION", "ARCADE"];
    int Next() { for (int i = 0; i < 12; i++) if (!Rec(Level.All[i]).Clear) return i; return Math.Min(lastLevel, 11); }
    bool Open(int i) => i == 0 || i >= 12 || everything || Rec(Level.All[i - 1]).Clear || Rec(Level.All[i]).Clear;
    int Stars(Level l) { var r = Rec(l); return (r.Clear ? 1 : 0) + (AllBuns(l, r.Goldens, r.Flawless) ? 1 : 0) + (r.Best > 0 && r.Best <= l.Par ? 1 : 0); }
    static bool AllBuns(Level l, int got, bool flawless) => l.Goldens == 0 ? flawless : BitOperations.PopCount((uint)got) >= l.Goldens;
    (float X, float Y) Spot(int i) => (VW * (.2f + i % 3 * .3f), i % 3 == 1 ? 300 : 372);
    (float X, float Y) Stand() => screen == Screen.Wardrobe ? (Max(230, VW * .2f), 470) : Spot(mapAt);
    int MapWorld => mapAt >= 12 ? 1 : mapAt / 3 + 1;
    void Select(int to)
    {
        if (to < 0 || to > 14 || to == mapAt) { Fx("deny", .4f); return; }
        Fx("move"); if (to / 3 != mapAt / 3) mapFlash = 1;
        mapFrom = mapAt; mapAt = to; (hopX, hopY) = to / 3 != mapFrom / 3 ? (to > mapFrom ? -80 : VW + 80, 300) : (sim.x, sim.y); hopT = 0; squashV += 7; sim.face = to > mapFrom; if (visible) KeepLayers(MapWorld, 1);
    }
    void AnimateMenu(float dt)
    {
        now += dt; mapFlash = Max(0, mapFlash - dt * 2.4f); kick = 0; hurtFlash = 0; rushMix = 0;
        var (tx, ty) = Stand(); bool was = hopT < 1; hopT = Min(1, hopT + dt * 2.6f); float k = hopT;
        sim.prevX = sim.x; sim.prevY = sim.y; sim.x = hopX + (tx - hopX) * k; sim.y = hopY + (ty - hopY) * k - Sin(k * PI) * 130;
        if (!was) { sim.x = tx; sim.y = ty; }
        sim.prevX = sim.x; sim.prevY = sim.y; sim.grounded = k >= 1; sim.vy = k < .5f ? -400 : 600; if (k >= 1) sim.vy = 0;
        if (was && k >= 1) { squashV -= 9; Emit(0, tx, ty, 8, White, 160, 9, .35f, -40, 6); Fx("land", .5f); }
        AnimateBun(dt); MoveParticles(dt);
    }
    Sim puppet;
    void MenuScene()
    {
        int w = screen == Screen.Wardrobe ? 4 : MapWorld; float drift = now * 60 + mapAt * 90;
        Backdrop(w, drift, 0, .8f);
        if (screen == Screen.Wardrobe)
        {
            var (px, py) = Stand(); Glow(px, py - 60, 520, Fade(BandColor, .5f));
            for (int i = 0; i < 4; i++) Sprite(Art.Slab4_0 + (i == 0 ? 0 : i == 3 ? 2 : 1), px - 96 + i * 48, py, 48.05f, 60);
        }
        else
        {
            for (int i = 0; i < 2; i++)
            {
                var a = Spot(i); var b = Spot(i + 1);
                for (int j = 1; j < 9; j++) { float k = j / 9f, on = Open(mapAt / 3 * 3 + i + 1) ? 1 : .3f; Disc(a.X + 100 + (b.X - a.X - 200) * k, a.Y + (b.Y - a.Y) * k + 16 + 20 * Sin(k * PI), 5, Fade(White, on * (.45f + .4f * Sin(now * 5 - j)))); }
            }
            for (int i = 0; i < 3; i++) Island(mapAt / 3 * 3 + i);
        }
        Particles(); Bun(sim.x, sim.y);
        if (mapFlash > 0) Box(0, 0, VW, VH, Fade(Ink, mapFlash));
    }
    void Island(int i)
    {
        var (x, y) = Spot(i); bool open = Open(i), here = i == mapAt; int w = i >= 12 ? i == 12 ? 1 : i == 13 ? 4 : Level.MapOf(Today).World : MapWorld;
        var tint = open ? White : new Color(110, 100, 140, 255);
        if (here) Glow(x, y + 20, 420, Fade(Blue, .55f));
        for (int k = 0; k < 4; k++) Sprite(Art.Slab1_0 + (w - 1) * 3 + (k == 0 ? 0 : k == 3 ? 2 : 1), x - 96 + k * 48, y, 48.05f, 60, tint);
        string name = i switch { 12 => "ORIGINAL", 13 => "ENDLESS", 14 => "DAILY RUN", _ => Level.All[i].Id }; Fit(name, x, y + 78, i < 12 ? 44 : 32, 220, here ? Gold : open ? White : Dim);
        if (!open) { Sprite(Art.Lock, x - 24, y - 62, 48, 56); return; }
        if (i >= 13) { int d = i == 13 ? longest : dailyDay == Today ? dailyBest : 0; Label(d > 0 ? $"{d} M" : "NOT PLAYED", x, y + 114, 23, Blue); return; }
        int s = Stars(Level.All[i]); for (int k = 0; k < 3; k++) Star(x - 40 + k * 40, y + 118, k < s ? 17 + Sin(now * 4 + k) : 13, k < s ? Gold : new Color(60, 40, 100, 255));
    }
    void MapScreen()
    {
        int page = mapAt / 3; Label(page < 4 ? $"WORLD {page + 1}" : "EXTRA", VW / 2, 46, 24, Blue); Label(WorldName[page], VW / 2, 84, 48);
        for (int i = 0; i < 5; i++) Disc(VW / 2 - 60 + i * 30, 124, i == page ? 8 : 5, i == page ? Gold : Fade(White, .5f));
        for (int i = 0; i < 3; i++) { var (x, y) = Spot(i); int at = page * 3 + i; if (Item(x - 130, y - 110, 260, 250, out _)) { if (at == mapAt) Enter(); else Select(at); } }
        if (page > 0) { if (Item(12, 280, 62, 90, out _)) Select(page * 3 - 1); Sprite(Art.Arrow, 22 - 4 * Sin(now * 5), 300, 44, 48, Gold, 0, true); }
        if (page < 4) { if (Item(VW - 74, 280, 62, 90, out _)) Select(page * 3 + 3); Sprite(Art.Arrow, VW - 66 + 4 * Sin(now * 5), 300, 44, 48, Gold); }
        focus = -1; // The map has its own cursor: Bun.
        float w = 760, px = VW / 2 - w / 2, py = VH - 176; Panel(px - 3, py - 3, w + 6, 152, Fade(Blue, .7f), 26); Panel(px, py, w, 146, new Color(19, 7, 46, 245), 24);
        if (mapAt >= 13)
        {
            var map = Level.MapOf(Today); int hours = 23 - DateTime.UtcNow.Hour; string next = hours > 0 ? $"NEXT MAP IN {hours} H" : $"NEXT MAP IN {60 - DateTime.UtcNow.Minute} MIN";
            Label(mapAt == 13 ? "ENDLESS" : $"TODAY'S MAP: {map.Name}", VW / 2, py + 38, 40, Gold);
            Fit(mapAt == 13 ? "THREE LIVES. A NEW ROUTE EVERY TIME. IT NEVER STOPS CHASING YOU." : map.Rule, VW / 2, py + 78, 22, w - 50, White);
            Label(mapAt == 13 ? $"LONGEST {longest} M" : $"TODAY {(dailyDay == Today ? dailyBest : 0)} M     {next}", VW / 2, py + 114, 24, Blue);
        }
        else
        {
            var l = Level.All[mapAt]; var r = Rec(l); bool open = Open(mapAt); Left(open ? l.Name : "LOCKED", px + 28, py + 38, 36, Gold);
            if (!open) Left("FINISH THE LEVEL BEFORE IT FIRST", px + 28, py + 92, 25, Dim);
            else
            {
                void Goal(float gx, bool done, string text) { Star(gx, py + 82, done ? 16 : 12, done ? Gold : new Color(74, 54, 116, 255)); Left(text, gx + 22, py + 83, 21, done ? White : Dim); }
                Goal(px + 42, r.Clear, "CLEAR IT"); Goal(px + 232, AllBuns(l, r.Goldens, r.Flawless), l.Goldens == 0 ? "NO DEATHS" : $"GOLDEN BUNS {BitOperations.PopCount((uint)r.Goldens)}/{l.Goldens}"); Goal(px + 522, r.Best > 0 && r.Best <= l.Par, $"UNDER {l.Par:0} S");
                Left(r.Best > 0 ? $"BEST TIME {Clock(r.Best)}" : "NO TIME YET", px + 28, py + 121, 22, Blue); if (r.Score > 0) RightLabel($"HIGH SCORE {r.Score}", px + w - 28, py + 121, 22, Blue);
            }
        }
        Coins(VW - 34, 40); Hint(touch ? "TAP A LEVEL TWICE TO PLAY" : padUsed ? "A PLAY     B BACK     Y WARDROBE" : "ENTER PLAY     ESC BACK     E WARDROBE");
        if (touch && Button("BACK", 80, 40, 120, Pink, 48, 24)) Back();
    }
    void Coins(float right, float y) { string s = wallet.ToString(); RightLabel(s, right, y, 30); Sprite(34, right - Measure(s, 30) - 44, y - 18, 36, 36); }
    void Hint(string s) => Label(s, VW / 2, VH - 13, 16, Fade(White, .8f));
    void Enter()
    {
        if (!Open(mapAt)) { Fx("deny"); squashV -= 6; return; }
        int at = mapAt; sim.vy = -500;
        Cross(() => { if (at >= 13) Endless(at == 14); else Start(Level.All[at]); });
    }
    void Start(Level l) { daily = false; if (l.Index < 12) lastLevel = l.Index; screen = Screen.Play; Begin(l); Go(Screen.Play); }
    void Endless(bool today) { daily = today; screen = Screen.Play; day = Today; Begin(today ? Level.Today(day) : Level.Shuffle(seed != 0 ? seed : Environment.TickCount & 0xffffff)); Go(Screen.Play); }

    // Wardrobe
    static readonly string[] BandName = ["CLASSIC", "CHERRY", "MINT", "HONEY", "GRAPE", "BUBBLEGUM", "STEALTH", "CLOUD", "RAINBOW"], HatName = ["NO HAT", "PARTY", "CROWN", "WIZARD", "PROPELLER", "SANTA", "HEADPHONES", "VIKING", "HALO"];
    static readonly int[] BandPrice = [0, 60, 60, 90, 90, 120, 150, 200, 500], HatPrice = [0, 120, 400, 300, 180, 220, 260, 350, 600];
    void WardrobeScreen()
    {
        float left = Max(430, VW * .37f), cell = Min(150, (VW - left - 40) / 5), gap = cell + 6; Label("WARDROBE", Stand().X, 70, 46); Coins(VW - 34, 40);
        Label(HatName[set.Hat] + " + " + BandName[set.Band], Stand().X, 575, 24, Gold);
        for (int kind = 0; kind < 2; kind++)
        {
            float top = kind == 0 ? 96 : 372; Left(kind == 0 ? "HEADBANDS" : "HATS", left, top - 18, 26, Blue);
            for (int i = 0; i < 9; i++)
            {
                float x = left + i % 5 * gap, y = top + 4 + i / 5 * 118, h = 110; bool own = ((kind == 0 ? bands : hats) >> i & 1) != 0, worn = (kind == 0 ? set.Band : set.Hat) == i; int price = (kind == 0 ? BandPrice : HatPrice)[i];
                bool hit = Item(x, y, cell, h, out bool on);
                Panel(x, y, cell, h, on ? White : worn ? Gold : Fade(Dim, .5f), 18); Panel(x + 3, y + 3, cell - 6, h - 6, worn ? new Color(70, 38, 110, 255) : new Color(27, 10, 60, 250), 16);
                float cx = x + cell / 2, bob = on ? 3 * Sin(now * 8) : 0;
                if (kind == 0) { var c = i == 8 ? Hue(now * 90) : Bands[i]; for (int k = -1; k < 6; k++) { float a = Sin(now * 5 + k * .8f) * 4, b = Sin(now * 5 + (k + 1) * .8f) * 4; if (k < 0) Panel(cx - 41, y + 28 + bob, 82, 28, Fade(White, .16f), 10); else for (int j = 0; j < 4; j++) Disc(cx - 33 + (k + j / 4f) * 12, y + 42 + a + (b - a) * j / 4 + bob, 8.5f, c); } }
                else if (i > 0) Center(Art.HatParty + i - 1, cx, y + 44 + bob, .92f); else Sprite(39, cx - 24, y + 18 + bob, 48, 50);
                if (own) Fit(worn ? "WEARING" : "OWNED", cx, y + 90, 18, cell - 16, worn ? Gold : Dim);
                else { Sprite(34, cx - 34, y + 78, 24, 24); Left(price.ToString(), cx - 6, y + 91, 22, wallet >= price ? White : Pink); }
                if (hit) Buy(kind, i, own, price);
            }
        }
        Hint(touch ? "TAP TO BUY OR WEAR" : padUsed ? "A BUY OR WEAR     B BACK" : "ENTER BUY OR WEAR     ESC BACK"); if (touch && Button("BACK", 80, 40, 120, Pink, 48, 24)) Back();
        if ((shopT -= frameT) > 0) Label(shopNote, Stand().X, 250, 26, Pink);
    }
    void Buy(int kind, int i, bool own, int price)
    {
        if (!own)
        {
            if (wallet < price) { Fx("deny"); shopNote = $"{price - wallet} MORE COINS"; shopT = 1.3f; return; }
            wallet -= price; if (kind == 0) bands |= 1 << i; else hats |= 1 << i; Fx("golden"); Emit(1, sim.x, sim.y - 50, 36, Gold, 520, 14, 1, 260, 120); Ring(sim.x, sim.y - 50, 220, Gold, .6f);
        }
        else Fx("box");
        if (kind == 0) set.Band = i; else set.Hat = i; squashV += 9; SaveProgress();
    }

    // Settings
    void SettingsScreen()
    {
        Shade(.72f); float cx = VW / 2, w = 620, x = cx - w / 2, y = 74; Panel(x - 34, 24, w + 68, VH - 48, new Color(24, 9, 56, 250), 30); Label("SETTINGS", cx, y - 8, 44); y += 56;
        void Slide(string name, ref float v)
        {
            Item(x, y - 22, w, 44, out bool on); int me = fresh.Count - 1; sliders.Add(me); if (on) Panel(x - 10, y - 23, w + 20, 46, Fade(Blue, .28f), 16);
            Left(name, x + 8, y, 26, on ? Gold : White); float bx = cx + 10, bw = 280;
            if (on && nudge != 0) { v = Math.Clamp(Round(v * 10 + nudge) / 10, 0, 1); Fx("move"); }
            var m = Pointer; if (IsMouseButtonDown(MouseButton.Left) && m.X > bx - 16 && m.X < bx + bw + 16 && Abs(m.Y - y) < 22) { float n = Math.Clamp(Round((m.X - bx) / bw * 20) / 20, 0, 1); if (n != v) { v = n; Fx("move"); focus = me; } }
            Panel(bx, y - 7, bw, 14, new Color(62, 40, 112, 255), 7); if (v > .03f) Panel(bx, y - 7, bw * v, 14, Blue, 7); Disc(bx + bw * v, y, 13, White);
            y += 48;
        }
        bool Flip(string name, ref bool v, string note = "")
        {
            bool hit = Item(x, y - 22, w, 44, out bool on); if (on) Panel(x - 10, y - 23, w + 20, 46, Fade(Blue, .28f), 16);
            Left(name, x + 8, y, 26, on ? Gold : White); if (note != "") Left(note, x + 22 + Measure(name, 26), y + 1, 17, Dim);
            if (hit || on && nudge != 0) { v = !v; Fx("select"); hit = true; }
            Panel(x + w - 82, y - 14, 70, 28, v ? Mint : new Color(62, 40, 112, 255), 14); Disc(x + w - (v ? 26 : 68), y, 11, White);
            y += 45; return hit;
        }
        Slide("MUSIC", ref set.Music); Slide("EFFECTS", ref set.Sound); Slide("NARRATOR", ref set.Voice);
        Flip("CAPTIONS", ref set.Captions); Flip("SCREEN SHAKE", ref set.Shake); Flip("GLOW", ref set.Glow, "OFF IS FASTER"); Flip("BEST RUN GHOST", ref set.Ghost); Flip("TIMER", ref set.Timer);
        if (Flip("ASSIST", ref set.Assist, "NOTHING HURTS. NO BEST TIMES")) { if (overlayFrom == Screen.Pause) { sim.assist = set.Assist; tainted |= set.Assist; } }
#if !BROWSER
        if (Flip("FULLSCREEN", ref set.Fullscreen, "F11")) todo = () => ToggleBorderlessWindowed();
#endif
        if (Button("DONE", cx, Min(VH - 62, y + 22), 220, Pink, 52, 28)) Back();
    }
    void CreditsScreen()
    {
        Shade(.78f); float cx = VW / 2, y = 78; Sprite(36, cx - 150, y - 50, 300, 80); y += 78;
        void Row(string a, string b) { Label(a, cx, y, 21, Blue); y += 32; Fit(b, cx, y, 28, VW - 80); y += 52; }
        Row("MUSIC", "JUHANI JUNKALA"); Row("NARRATOR", "THE VOICE FROM THE ORIGINAL BUN CLIP"); Row("LETTERING", "LILITA ONE BY JUAN MONTOREANO"); Row("ENGINE", "RAYLIB   RAYLIB-CS   .NET NATIVE AOT"); Row("INSPIRED BY", "BUN, THE FAST ONE");
        Label("THANK YOU FOR PLAYING!", cx, y + 8, 36, Gold);
        if (Button("BACK", cx, VH - 70, 220, Pink, 52, 28)) Back();
    }
    void PauseScreen()
    {
        Shade(.7f); float cx = VW / 2; Label("PAUSED", cx, 110, 66); Label(sim.L.Daily ? "DAILY RUN   " + sim.L.Name : sim.L.Endless ? "ENDLESS" : $"{(sim.L.Classic ? "" : sim.L.Id + "   ")}{sim.L.Name}", cx, 168, 26, Blue);
        if (Button("RESUME", cx, 246, 330, Pink)) todo = Resume;
        if (Button("RESTART", cx, 316, 330, new Color(255, 120, 30, 255))) Cross(Again);
        if (Button("SETTINGS", cx, 386, 330, new Color(38, 120, 220, 255))) { Fx("select"); overlayFrom = Screen.Pause; todo = () => Go(Screen.Settings); }
        if (Button("LEAVE", cx, 456, 330, new Color(124, 80, 235, 255))) Cross(Leave);
        string a = touch ? "USE THE BUTTONS ON SCREEN" : padUsed ? "A JUMP    X DASH    DOWN IN AIR SLAM    Y RUSH" : "ARROWS OR WASD MOVE    SPACE JUMP    SHIFT DASH    DOWN IN AIR SLAM    E RUSH";
        Panel(cx - Min(VW - 40, 1020) / 2, 540, Min(VW - 40, 1020), 92, new Color(27, 10, 60, 235), 20); Fit(a, cx, 570, 22, Min(VW - 80, 980)); Fit("DOWN + JUMP DROPS THROUGH A PLATFORM.  HITS IN A ROW BUILD YOUR COMBO.  FULL BOLT = BUN RUSH", cx, 604, 18, Min(VW - 80, 980), Dim);
    }
    void Resume() { Fx("back"); Go(Screen.Play); lag = 0; }
    void Again() { if (sim.L.Endless) Endless(daily); else { screen = Screen.Play; Begin(sim.L); Go(Screen.Play); } }
    /// The world of the next level, ready before it is asked for.
    void FetchNext() { if (visible && !sim.L.Endless && sim.L.Index < 11) Fetch(Level.All[sim.L.Index + 1].World); }
    void Leave() { mapAt = sim.L.Endless ? daily ? 14 : 13 : sim.L.Index; if (visible) KeepLayers(MapWorld, 1); Go(Screen.Levels); }

    void ResultsScreen()
    {
        var l = sim.L; Shade(Min(.55f, resultT * 1.4f)); float slide = 1 - Min(1, resultT * 3), cx = VW / 2, w = 780, x = cx - w / 2, y = 64 - slide * slide * 500;
        Panel(x - 3, y - 3, w + 6, 482, Fade(Gold, .9f), 32); Panel(x, y, w, 476, new Color(25, 9, 58, 250), 30);
        void Stat(string name, string value, float sy, Color c, string note = "") { Left(name, x + 60, sy, 25, Dim); RightLabel(value, x + w - 60, sy, 29, c); if (note != "") Label(note, cx + 30, sy, 21, Gold); }
        float Count(float at) => Math.Clamp((resultT - at) * 1.8f, 0, 1);
        if (l.Endless)
        {
            Label(sim.won ? "YOU REACHED THE END!" : daily ? l.Name : "RUN OVER!", cx, y + 58, 54, Gold); Label($"{(int)(Distance * Count(.3f))} M", cx, y + 160, 100);
            Label(newRecord ? "NEW RECORD!" : $"BEST {(daily ? dailyBest : longest)} M", cx, y + 236, 30, newRecord ? Gold : Blue);
            Stat("SCORE", ((int)(sim.score * Count(.5f))).ToString(), y + 304, White); Stat("COINS", "+" + sim.coins, y + 348, Gold); Stat("BEST COMBO", sim.bestCombo.ToString(), y + 392, White);
        }
        else
        {
            var r = Rec(l); Fit(l.Classic ? "COURSE CLEAR!" : l.Boss > 0 ? "BOSS UNINSTALLED!" : l.Name + " CLEAR!", cx, y + 52, 50, w - 80, Gold);
            bool[] done = [true, AllBuns(l, r.Goldens, r.Flawless), r.Best > 0 && r.Best <= l.Par]; string[] what = ["CLEARED", l.Goldens == 0 ? "NO DEATHS" : $"GOLDEN BUNS {BitOperations.PopCount((uint)r.Goldens)}/{l.Goldens}", $"UNDER {l.Par:0} S"];
            for (int i = 0; i < 3; i++)
            {
                float sx = cx + (i - 1) * 220, k = Math.Clamp((resultT - .5f - i * .35f) * 4, 0, 1), sz = done[i] ? 46 * (k + .5f * Sin(k * PI)) : 0;
                Star(sx, y + 140, 44, new Color(62, 40, 112, 255)); if (sz > 1) { Glow(sx, y + 140, 170 * k, Fade(Gold, .5f)); Star(sx, y + 140, sz, Gold, (1 - k) * 200 + 4 * Sin(now * 2 + i)); }
                Fit(what[i], sx, y + 198, 21, 200, done[i] ? White : Dim);
                if (done[i] && k > 0 && (starsRung >> i & 1) == 0) { starsRung |= 1 << i; Fx("tier", .9f, 1 + i * .16f); }
            }
            Stat("TIME", Clock(sim.time), y + 246, White, newBest ? "NEW BEST!" : ""); Stat("SCORE", ((int)(sim.score * Count(.6f))).ToString(), y + 290, White, newRecord ? "HIGH SCORE!" : "");
            Stat("COINS", "+" + (sim.coins + bonus), y + 334, Gold, bonus > 0 ? $"BONUS {bonus}" : ""); Stat("BEST COMBO", sim.bestCombo.ToString(), y + 378, White); Stat("DEATHS", sim.deaths.ToString(), y + 422, sim.deaths == 0 ? Mint : White, sim.deaths == 0 ? "FLAWLESS!" : "");
        }
        if (tainted) Label("ASSIST WAS ON, SO THE TIME AND SCORE WERE NOT KEPT", cx, y + 458, 16, Dim);
        if (resultT < .6f) return;
        float by = y + 536; bool more = !l.Endless && l.Index < 11;
        if (more) { if (Button("NEXT", cx - 240, by, 220, Pink)) Cross(() => Start(Level.All[l.Index + 1])); }
        else if (l.Index == 11 && !l.Endless) { if (Button("CREDITS", cx - 240, by, 220, Pink)) Cross(() => { ToTitle(); Go(Screen.Credits); }); }
        if (Button("AGAIN", more || l.Index == 11 && !l.Endless ? cx : cx - 120, by, 220, new Color(255, 120, 30, 255))) Cross(Again);
        if (Button("MAP", more || l.Index == 11 && !l.Endless ? cx + 240 : cx + 120, by, 220, new Color(38, 120, 220, 255))) Cross(Leave);
    }
    int starsRung;

    void Hud()
    {
        var l = sim.L; bool ready = sim.hype >= 100 && sim.rush <= 0;
        if (hurtFlash > 0) { var c = Fade(new Color(255, 20, 70, 255), hurtFlash * .9f); var n = Fade(c, 0); DrawRectangleGradientEx(new Rectangle(0, 0, VW * .3f, VH), c, c, n, n); DrawRectangleGradientEx(new Rectangle(VW * .7f, 0, VW * .3f, VH), n, n, c, c); }
        // Rush meter, coins and golden buns.
        Panel(14, 12, 330, 92, new Color(17, 6, 42, 200), 24);
        var glow = sim.rush > 0 ? Hue(now * 400) : ready ? Hue(now * 160) : Lerp(Blue, Gold, hypeShown / 100); if (ready || sim.rush > 0) Glow(44, 38, 110 + 14 * Sin(now * 12), Fade(glow, .8f));
        Sprite(Art.Bolt, 24, 16, 40, 44); Panel(70, 24, 258, 26, new Color(58, 34, 104, 255), 13); float fill = 252 * Math.Clamp(hypeShown / 100, 0, 1); if (fill > 8) Panel(73, 27, fill, 20, glow, 10);
        if (ready) Label(touch ? "RUSH!" : Keys("{RUSH}  RUSH!"), 199, 38, 21 + Sin(now * 9)); else if (sim.rush > 0) Label("BUN RUSH!", 199, 38, 20);
        float coin = 32 + 40 * Max(0, coinT); Sprite(34, 42 - coin / 2, 80 - coin / 2, coin, coin); Left(sim.coins.ToString(), 64, 81, 28);
        for (int i = 0; i < Math.Min(l.Goldens, 3); i++) { bool got = (sim.goldens >> i & 1) != 0, had = (Rec(l).Goldens >> i & 1) != 0; Sprite(got || had ? Art.Golden : Art.GoldenEmpty, 170 + i * 42, 62, 36, 36, got || !had ? null : Fade(White, .55f)); }
        if (sim.deaths > 0 && !l.Endless) { Sprite(Art.Skull, 298, 66, 26, 28, Fade(White, .85f)); if (l.Goldens == 0 || sim.deaths > 0) Fit(sim.deaths.ToString(), 334, 81, 20, 30, Dim); }
        // Time and score.
        if (set.Timer || l.Endless)
        {
            string t = l.Endless ? $"{Distance} M" : Clock(sim.time); float tw = l.Endless ? Measure(t, 40) : DigitsWidth(t, 38), rx = VW - (touch ? 100 : 26);
            if (l.Endless) RightLabel(t, rx, 38, 42, Gold); else Digits(t, rx - tw, 38, 38, sim.time <= l.Par ? White : Dim);
            RightLabel(((int)scoreShown).ToString(), rx, 76, 23, Blue);
        }
        if (l.Endless) for (int i = 0; i < 3; i++) Sprite(39, VW / 2 - 70 + i * 48, 16, 42, 44, i < sim.lives && sim.deaths == 0 ? White : new Color(60, 40, 90, 200));
        if (l.Quirk == Quirk.Bugs) for (int i = 0; i < Sim.LifeBugs; i++) { Disc(VW / 2 - 50 + i * 20, 76, 9, Ink); Disc(VW / 2 - 50 + i * 20, 76, 6, i < sim.squashed ? Mint : new Color(120, 96, 170, 255)); }
        if (sim.combo >= 3)
        {
            float k = sim.comboT / 2.6f, size = 58 + Min(sim.combo, 40) * .5f + 14 * Max(0, k - .9f) * 10; int tier = Sim.Tier(sim.combo); var c = TierColor[tier]; float rx = VW - 30;
            RightLabel(sim.combo.ToString(), rx, 160, size, c); RightLabel(tier > 0 ? $"COMBO X{sim.Multiplier}" : "COMBO", rx, 206, 23, White); Panel(rx - 130, 224, 130, 9, Fade(Ink, .7f), 4); if (k > .05f) Panel(rx - 130 * k, 224, 130 * k, 9, c, 4);
        }
        if (tierT > 0) { float k = tierT / 1.5f, pop = k > .85f ? 1 + (k - .85f) * 5 : 1; Label(TierName[tierShown], VW / 2, 226 - (1 - k) * 24, 56 * pop, Fade(TierColor[tierShown], Min(1, k * 4))); }
        if (l.Boss > 0 && sim.bossState != Sim.Boss.Asleep && sim.bossHp > 0)
        {
            float w = 460, x = VW / 2 - w / 2 + 90, top = VH - 40; Panel(x - 270, top - 6, w + 280, 38, new Color(17, 6, 42, 220), 18); RightLabel(l.Boss == 1 ? "LEGACY BUNDLER" : "SEGFAULT", x - 12, top + 14, 25, Pink); Panel(x, top, w, 26, new Color(58, 34, 104, 255), 12); float part = (w - 8) / sim.bossMax;
            for (int i = 0; i < sim.bossHp; i++) Panel(x + 5 + i * part, top + 4, part - 3, 18, sim.bossHurt > 0 ? White : Pink, 8);
        }
        if (bannerT > 0)
        {
            float k = Min(1, (1.9f - bannerT) * 5), o = Min(1, bannerT * 4), h = 66 * k * o; Box(0, 146 - h / 2, VW, h, new Color(17, 6, 42, 170)); Box(0, 146 - h / 2 - 3, VW, 3, Pink); Box(0, 146 + h / 2, VW, 3, Blue);
            if (h > 40) Label(banner, VW / 2 + (1 - k) * 600 - (1 - o) * 600, 147, 46, Gold);
        }
        if (cardT > 0 && (!l.Endless || l.Daily) && sim.checkpoint < 0)
        {
            float k = Min(1, (2.6f - cardT) * 3), o = Min(1, cardT * 3), sx = VW / 2 - (1 - k * k) * 700 + (1 - o) * 900; float wide = l.Daily ? 780 : 520; Panel(sx - wide / 2, 208, wide, l.Daily ? 162 : 122, new Color(17, 6, 42, 225), 28); if (l.Daily) Fit(l.Rule, sx, 338, 24, wide - 50, White);
            Label(l.Daily ? "TODAY'S MAP" : l.Classic ? "FROM THE FIRST RELEASE" : $"WORLD {l.World}   LEVEL {l.Id}", sx, 240, 24, Blue); Fit(l.Name, sx, 288, 52, 480);
        }
        if (l.Index == 0 && !sim.started && cardT <= 0) Fit(touch ? "HOLD THE ARROW TO RUN" : padUsed ? "LEFT STICK TO RUN" : "ARROWS OR A AND D TO RUN", VW / 2, 270, 34, VW - 80, Gold);
        if (rushHint > 0 && ready && bannerT <= 0) Label(Keys(touch ? "TAP THE BOLT FOR A BUN RUSH!" : "PRESS {RUSH} FOR A BUN RUSH!"), VW / 2, 146, 31 + 2 * Sin(now * 9), Gold);
        if (set.Captions && captionT > 0 && screen == Screen.Play)
        {
            // Words appear as he says them.
            float size = 26, w = Measure(caption, size) + 78, k = Min(1, captionAge * 7) * Min(1, captionT * 5), x = VW / 2 - w / 2, y = VH - (l.Boss > 0 ? 104 : 66) + (1 - k) * 40; int n = Math.Clamp((int)(captionAge / Max(.2f, speakTotal) * caption.Length * 1.25f) + 3, 0, caption.Length);
            Panel(x - 2, y - 2, w + 4, 50, Fade(speaking != null ? Gold : Dim, k), 22); Panel(x, y, w, 46, Fade(new Color(24, 9, 56, 255), k), 21);
            Sprite(Art.Mic, x + 16, y + 6, 26, 34, Fade(White, k), speaking != null ? 9 * Sin(now * 22) : 0); Left(caption[..n], x + 54, y + 24, size, Fade(White, k));
        }
        if (touch && screen == Screen.Play) TouchPads();
    }
    float speakTotal => captionAge + captionT - .7f;
    (float X, float Y, float R)[] Pads => [(84, VH - 92, 66), (232, VH - 92, 66), (VW - 92, VH - 100, 76), (VW - 252, VH - 78, 60), (VW - 222, VH - 218, 54), (VW - 84, VH - 262, 58), (VW - 48, 44, 34)];
    void TouchPads()
    {
        var p = Pads;
        for (int i = 0; i < p.Length; i++)
        {
            if (i == 5 && (sim.hype < 100 || sim.rush > 0)) continue; var (x, y, r) = p[i]; bool on = (padsDown >> i & 1) != 0;
            Disc(x, y, r, Fade(i == 5 ? Hue(now * 160) : White, on ? .5f : .22f)); Disc(x, y, r - 5, Fade(Ink, on ? .25f : .5f));
            switch (i)
            {
                case 0: Sprite(Art.Arrow, x - 26, y - 28, 52, 56, null, 0, true); break;
                case 1: Sprite(Art.Arrow, x - 26, y - 28, 52, 56); break;
                case 5: Sprite(Art.Bolt, x - 26, y - 29, 52, 58); break;
                case 6: Box(x - 11, y - 12, 8, 24, White); Box(x + 3, y - 12, 8, 24, White); break;
                default: Label(i == 2 ? "JUMP" : i == 3 ? "DASH" : "SLAM", x, y, i == 2 ? 28 : 21); break;
            }
        }
    }
}
