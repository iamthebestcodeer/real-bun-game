#if RECORD
using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
partial class Game
{
    /// Small numbered stills of a run, for picking shots.
    void Scout(string id, string file)
    {
        SetTraceLogLevel(TraceLogLevel.None); SetConfigFlags(ConfigFlags.HiddenWindow); InitWindow(1280, 704, "Bun Run"); LoadArt(); everything = true; const int W = 400, H = 225;
        var one = LoadRenderTexture(1280, 720); ToTitle(); Render(one); Start(Level.All.Find(l => l.Id == id)); script = Route(id); scriptAt = 0; List<Image> stills = []; float t = 0;
        for (int f = 0; !sim.won && f < 6000; f++)
        {
            int c = sim.coins, k = sim.combo, b = sim.bossHp, g = sim.goldens; Advance(1 / 60f); t = f / 60f;
            if (sim.goldens != g) Console.WriteLine($"{t:F1} golden"); if (sim.bossHp != b) Console.WriteLine($"{t:F1} boss {sim.bossHp}"); if (sim.combo / 10 > k / 10) Console.WriteLine($"{t:F1} combo {sim.combo}");
            if (f % 36 == 0) { Render(one); var i = LoadImageFromTexture(one.Texture); ImageFlipVertical(ref i); ImageResize(ref i, W, H); ImageDrawRectangle(ref i, 0, H - 26, 70, 26, Color.Black); ImageDrawText(ref i, $"{t:F1}", 4, H - 24, 24, Color.Yellow); stills.Add(i); }
        }
        var sheet = GenImageColor(W * 7, H * ((stills.Count + 6) / 7), Color.Black);
        for (int i = 0; i < stills.Count; i++) ImageDraw(ref sheet, stills[i], new(0, 0, W, H), new(i % 7 * W, i / 7 * H, W, H), Color.White);
        ExportImage(sheet, file); Console.WriteLine($"{id} won at {t:F1}"); CloseWindow();
    }

    /// One cut of the trailer. PLACE is a course, a hat, endless or end. From is seconds into the run. Lengths are in beats of the music.
    record Take(string Place, float From, float Beats, string Big = "", string Small = "", int Hat = 0, int Band = 0, float Zoom = 1, float Speed = 1, bool Rush = false, float Show = 99);
    const float Beat = 60 / 154f;
    static Take[] cuts =
    [
        new("1-2", .15f, 8, Zoom: 1.55f), new("1-2", 3.3f, 8, "LOGO"),
        new("1-2", 6.75f, 8, "THE SERVER ROOM", "WORLD 1"), new("2-1", 14.3f, 8, "NODE_MODULES", "WORLD 2", 3, 3), new("3-1", 17.9f, 8, "THE CLOUD", "WORLD 3", 4, 5), new("4-2", 16.4f, 8, "PRODUCTION", "WORLD 4", 7, 1),
        new("1-2", 9.7f, 10, "GO ON A BUN RUSH", "FILL THE BOLT", 2, 8, Rush: true),
        new("hat", 0, 1, "DRESS THE BUN", "", 1, 1, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 2, 4, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 3, 3, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 4, 2, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 5, 1, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 7, 6, 1.9f),
        new("2-3", 11.95f, 4, "BEAT THE BOSSES", Show: 2), new("4-3", 6.35f, 4, "UNINSTALL THEM", Show: 3), new("4-3", 27.75f, 6, Zoom: 1.15f),
        new("3-3", 10.9f, 2, "12 LEVELS"), new("4-1", 14.65f, 2, "12 LEVELS", "", 6, 5), new("endless", 640, 2, "ENDLESS MODE", "", 4, 2), new("original", 20, 2, "THE ORIGINAL COURSE"),
        new("end", 0, 16)
    ];
    /// What the narrator says, and on which beat.
    static (float At, string Line)[] script2 = [(.6f, "start"), (8.2f, "move2"), (18, "watch"), (24.4f, "clean"), (33, "up"), (41, "warn"), (46.3f, "love"), (49.6f, "whoa2"), (58.2f, "nice3"), (62, "love2"), (65.3f, "nice"), (68.4f, "watch"), (74.2f, "finale"), (79, "coins2"), (83, "ride"), (88, "bun"), (89.6f, "move"), (96.5f, "love")];
    /// The fifteen second version for social media. It opens on action, because the first frame is the preview.
    static bool brief;
    static void Shorten()
    {
        brief = true; cuts =
        [
            new("1-2", .62f, 4, Zoom: 1.5f), new("1-2", 3.3f, 2, "LOGO"), new("1-2", 7.0f, 2, "JUMP. DASH. SMASH."), new("2-1", 14.35f, 4, "JUMP. DASH. SMASH.", "", 3, 3),
            new("3-1", 19.85f, 2, "FIND GOLDEN BUNS", "", 4, 5), new("4-2", 18.3f, 2, "FIND GOLDEN BUNS", "", 7, 1), new("1-2", 9.75f, 4, "GO ON A BUN RUSH", "", 2, 8, Rush: true),
            new("hat", 0, 1, "DRESS THE BUN", "", 1, 1, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 3, 3, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 4, 2, 1.9f), new("hat", 0, 1, "DRESS THE BUN", "", 7, 6, 1.9f),
            new("2-3", 11.95f, 2, "BEAT THE BOSSES"), new("4-3", 27.95f, 6, Zoom: 1.2f), new("end", 0, 8)
        ];
        script2 = [(.15f, "start"), (4.2f, "move2"), (8.2f, "clean"), (12.3f, "love"), (14.2f, "whoa"), (16.6f, "whoa2"), (20.1f, "nice3"), (24.4f, "nice"), (27.5f, "finale"), (33, "bun"), (34.6f, "move")];
    }
    List<string> cues; float cueT; bool heardAll;
    void Cue(string name, float volume, float pitch, float px)
    {
        if (heardAll || heard.TryGetValue(name, out float last) && now - last < .03f && last <= now) return; heard[name] = now;
        float pan = float.IsNaN(px) ? .5f : Math.Clamp(.5f + (px - camX - VW / 2) / VW * .5f, .2f, .8f); cues.Add(FormattableString.Invariant($"{cueT:F4} {name} {volume:F3} {pitch:F3} {pan:F3}"));
    }
    void Slam(string big, string small, float t, float left)
    {
        float fit = Min(60, 60 * 700 / Measure(big, 60)), k = Min(1, t / .13f), away = Math.Clamp(left / .1f, 0, 1), y = small == "" ? 62 : 82, w = Measure(big, fit) + 70;
        Panel(VW / 2 - w / 2, y - 39, w, 76, Fade(new Color(17, 6, 42, 235), k * away), 24); Label(big, VW / 2, y, fit * (1 + (1 - k) * 1.1f), Fade(Gold, k * away));
        if (small != "") { float sw = Measure(small, 25) + 40; Panel(VW / 2 - sw / 2, 12, sw, 38, Fade(Pink, k * away), 14); Label(small, VW / 2, 31, 25, Fade(White, k * away)); }
    }
    /// The narrator's words, as the game shows them.
    void Caption(float time)
    {
        foreach (var (at, line) in script2)
        {
            float t = time - at * Beat, total = Length(line); if (t < 0 || t > total + .35f) continue; string s = lines[line].Caption;
            float size = 28, w = Measure(s, size) + 80, k = Min(1, t * 8) * Math.Clamp((total + .35f - t) * 6, 0, 1), x = VW / 2 - w / 2, y = VH - 58; int n = Math.Clamp((int)(t / total * s.Length * 1.25f) + 3, 0, s.Length);
            Panel(x - 2, y - 2, w + 4, 52, Fade(Gold, k), 22); Panel(x, y, w, 48, Fade(new Color(24, 9, 56, 255), k), 21); Sprite(Art.Mic, x + 16, y + 7, 26, 34, Fade(White, k), t < total ? 9 * Sin(t * 22) : 0); Left(s[..n], x + 54, y + 25, size, Fade(White, k));
        }
    }
    void Logo(float x, float y, float w, float t) { float k = Min(1, t / .16f), z = 1 + (1 - k) * 1.4f; w *= z; Glow(x, y, w * 1.25f, Fade(new Color(150, 60, 255, 255), .75f * k)); Sprite(36, x - w / 2, y - w * .1325f, w, w * .265f, Fade(White, k), Sin(t * 1.6f) * 1.2f); }
    /// Draws the trailer as raw 1920 x 1080 RGBA frames at 60 a second, bottom row first, and lists its sounds in a file. See tools/trailer.py.
    unsafe void Trailer(string list, string only)
    {
        SetTraceLogLevel(TraceLogLevel.None); SetConfigFlags(ConfigFlags.HiddenWindow); InitWindow(1280, 704, "Bun Run"); LoadArt(); everything = true; set.Captions = false; hats = bands = 511; wallet = 640; cues = [];
        var shot = LoadRenderTexture(1920, 1080); var final = LoadRenderTexture(1920, 1080); SetTextureFilter(shot.Texture, TextureFilter.Bilinear); ToTitle(); Render(shot);
        using var output = Console.OpenStandardOutput(); float beat = 0; int frame = 0; const float Dt = 1 / 60f; string card = ""; float cardBeat = 0;
        for (int n = 0; n < cuts.Length; n++)
        {
            var cut = cuts[n]; float begin = beat; beat += cut.Beats; int stop = (int)Round(beat * Beat * 60); bool use = only == "" || only.Split(',').Contains(n.ToString()); if (cut.Big != card) { card = cut.Big; cardBeat = begin; }
            float textEnd = beat; for (int j = n + 1; j < cuts.Length && cuts[j].Big == card; j++) textEnd += cuts[j].Beats; if (cut.Show < 99) textEnd = begin + cut.Show;
            if (!use) { frame = stop; continue; }
            set.Hat = cut.Hat; set.Band = cut.Band; heardAll = true; iris = 0; closing = false; script = null; heard.Clear();
            if (cut.Place is "hat" or "end")
            {
                if (cut.Place == "hat") { if (screen != Screen.Wardrobe) { Go(Screen.Wardrobe); for (int i = 0; i < 40; i++) Advance(Dt); } focus = 9 + cut.Hat; squashV += 12; Emit(1, sim.x, sim.y - 50, 14, Gold, 620, 12, .7f, 260, 120); }
                else { ToTitle(); Start(Level.All.Find(l => l.Id == "1-1")); script = Route("1-1"); scriptAt = 0; }
            }
            else if (cut.Place == "endless") { seed = 7; Endless(false); sim.x = cut.From * 48; sim.y = 60; sim.started = sim.assist = true; MoveCamera(0, true); script = [.. Enumerable.Repeat((byte)1, 900)]; scriptAt = 0; for (int i = 0; i < 70; i++) { Advance(Dt); iris = 0; } }
            else { Start(Level.All.Find(l => l.Id == cut.Place)); script = Route(cut.Place); scriptAt = 0; for (int i = 0; i < cut.From * 60; i++) { cardT = 0; Advance(Dt); iris = 0; } }
            if (cut.Rush) { sim.assist = true; }
            heardAll = false; int first = frame; if (cut.Place == "hat") { cueT = frame / 60f; Cue(cut.Hat % 2 == 0 ? "golden" : "box", .8f, 1, float.NaN); }
            for (; frame < stop; frame++)
            {
                float t = (frame - first) / 60f, b = frame / 60f / Beat; cueT = frame / 60f; cardT = 0; rushHint = 0; iris = 0; menuT += Dt;
                if (cut.Rush && t > .25f && sim.rush <= 0 && t < .3f) { sim.hype = 100; sim.Step(new() { Dir = 1, Rush = true }); }
                Advance(Dt * cut.Speed); iris = 0; if (cut.Place == "end") toastT = 0;
                Render(shot);
                // A push in on every cut that settles within a beat.
                float punch = 1 + .09f * Exp(-t * 11), zoom = cut.Zoom * punch * (cut.Place == "end" ? 1.0f : 1); if (cut.Zoom > 1.3f) zoom = (1 + (cut.Zoom - 1) * (1 - Min(1, Max(0, t - 1.9f) / 1.1f) * .999f)) * punch;
                float px = 960, py = 540; if (cut.Zoom > 1) { px = 960 + ((Px - camX + (cut.Place == "hat" ? 60 : 120)) * scale - 960) * Min(1, (zoom - 1) * 4); py = 540 + ((Py - camY - 60) * scale - 540) * Min(1, (zoom - 1) * 4); }
                float sw = 1920 / zoom, sh = 1080 / zoom, sx = Math.Clamp(px - sw / 2, 0, 1920 - sw), sy = Math.Clamp(py - sh / 2, 0, 1080 - sh);
                BeginTextureMode(final); ClearBackground(Color.Black); Rlgl.DisableColorBlend(); DrawTexturePro(shot.Texture, new(sx, 1080 - sy - sh, sw, -sh), new(0, 0, 1920, 1080), Vector2.Zero, 0, Color.White); Rlgl.DrawRenderBatchActive(); Rlgl.EnableColorBlend();
                BeginMode2D(new Camera2D { Zoom = scale }); float text = (b - cardBeat) * Beat, left = (textEnd - b) * Beat;
                if (cut.Big == "LOGO") { Box(0, 0, VW, VH, Fade(Ink, .45f * Min(1, t * 8) * Min(1, left * 5))); float up = Max(0, .3f - left) * 2600; Logo(VW / 2, VH * .42f - up, 820, t); }
                else if (cut.Place == "end") EndCard(t, stop / 60f - cueT);
                else if (cut.Big != "" && left > 0) Slam(cut.Big, cut.Small, text, left);
                if (cut.Place != "hat") Caption(cueT);
                if (n > 0 && t < .12f) Box(0, 0, VW, VH, Fade(White, (cut.Big == "LOGO" || cut.Place == "end" ? .9f : .4f) * (1 - t / .12f)));
                if (n == 0 && t < .25f && !brief) Box(0, 0, VW, VH, Fade(Color.Black, 1 - t / .25f));
                EndMode2D(); EndTextureMode();
                var image = LoadImageFromTexture(final.Texture); output.Write(new ReadOnlySpan<byte>(image.Data, 1920 * 1080 * 4)); UnloadImage(image);
            }
        }
        foreach (var (at, line) in script2) cues.Add(FormattableString.Invariant($"{at * Beat:F4} voice/{line} 1 1 .5")); cues.Add(FormattableString.Invariant($"{beat * Beat:F4} END 0 0 0")); File.WriteAllLines(list, cues); CloseWindow();
    }
    void EndCard(float t, float left)
    {
        Box(0, 0, VW, VH, Fade(Ink, .62f * Min(1, t * 6))); Logo(VW / 2, 165, 760, t);
        void Line(string s, float y, float at, float size, Color c, Color panel) { float k = Math.Clamp((t - at) / .13f, 0, 1); if (k <= 0) return; float w = Measure(s, size) + 80; Panel(VW / 2 - w / 2, y - size * .72f, w, size * 1.42f, Fade(panel, k), 26); Label(s, VW / 2, y, size * (1 + (1 - k) * .8f), Fade(c, k)); }
        Line("PLAY IT IN YOUR BROWSER", 340, Beat * (brief ? 1 : 2), 58, White, Pink); Line("OR GET IT FOR WINDOWS AND LINUX", 428, Beat * (brief ? 2 : 4), 34, Blue, new Color(17, 6, 42, 235)); int keep = set.Band; (int Hat, int Band)[] team = [(1, 1), (3, 3), (4, 2), (0, 0), (2, 4), (5, 5), (7, 6)];
        for (int i = 0; i < team.Length; i++)
        {
            float at = Beat * (brief ? 1.5f + i * .25f : 4 + i * .5f), k = Math.Clamp((t - at) / .22f, 0, 1); if (k <= 0) continue; set.Band = team[i].Band;
            float hop = Abs(Sin((t / Beat - i * .25f) * PI)), sq = .16f * (1 - Min(1, hop * 3)), w = 118 * (1 + sq), h = 114 * (1 - sq), x = VW / 2 + (i - 3) * 148, y = 632 - hop * 34 + (1 - k) * 200; var c = new Vector2(x, y - h / 2);
            Sprite(43, x - 44, 626, 88, 13, new Color(8, 2, 24, 140)); for (int foot = -1; foot <= 1; foot += 2) Sprite(46, x + foot * 25 - 14, y - 16, 28, 22);
            foreach (int id in new[] { Art.Body, Art.Band, i % 2 == 0 ? Art.FaceHappy : Art.FaceIdle }) Sprite(id, x - w / 2, y - h, w, h, id == Art.Band ? BandColor : null); if (team[i].Hat > 0) HatArt(team[i].Hat, c, w / 85, h / 82, 0, false, 1);
        }
        set.Band = keep; Box(0, 0, VW, VH, Fade(Color.Black, 1 - Min(1, left / .5f)));
    }
}
#endif
