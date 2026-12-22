using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
/// Draws a course and everything in it, in world units, interpolated between simulation ticks.
partial class Game
{
    float camX, camY, arena, look, shakeT, shakeX, shakeY, now, rushMix, blend;
    readonly Texture2D[] back = new Texture2D[12];
    float Px => sim.prevX + (sim.x - sim.prevX) * blend;
    float Py => sim.prevY + (sim.y - sim.prevY) * blend;
    readonly Task<Image>[] coming = new Task<Image>[12];
    // A backdrop on its way to the graphics card, a strip at a time.
    Texture2D arriving; Image parcel; int arrivingAt = -1, strip; const int Strip = 128;
    static string LayerFile(int i) => $"assets/bg/{(i % 3 == 0 ? "far" : i % 3 == 1 ? "mid" : "near")}{i / 3 + 1}.png";
    /// Starts unpacking a world's backdrops, so they are ready before they are drawn.
    void Fetch(int w)
    {
        for (int i = (w - 1) * 3; i < w * 3; i++) if (back[i].Id == 0 && i != arrivingAt && Here(LayerFile(i))) coming[i] ??= Unpack(LayerFile(i));
    }
    /// In the browser some art and music arrives while the game is already running.
#if BROWSER
    static bool Here(string file) => File.Exists(file);
#else
    static bool Here(string file) => true;
#endif
    /// Hands one strip of an unpacked backdrop to the graphics card each frame. A whole one at once is a visible hitch.
    void Pump()
    {
        if (arrivingAt >= 0) { Send(); return; }
        for (int i = 0; i < 12; i++)
        {
            if (coming[i] is not { } task) continue;
            if (task.Status == TaskStatus.Created) { task.RunSynchronously(); return; }
            if (task.IsCompleted) { Receive(i); return; }
        }
    }
    unsafe void Receive(int i)
    {
        parcel = Ready(coming[i]); coming[i] = null; arrivingAt = i; strip = 0;
        arriving = new() { Id = Rlgl.LoadTexture(null, parcel.Width, parcel.Height, parcel.Format, 1), Width = parcel.Width, Height = parcel.Height, Mipmaps = 1, Format = parcel.Format };
    }
    unsafe void Send()
    {
        if (strip < parcel.Height)
        {
            int rows = Math.Min(Strip, parcel.Height - strip), stride = GetPixelDataSize(parcel.Width, 1, parcel.Format);
            UpdateTextureRec(arriving, new Rectangle(0, strip, parcel.Width, rows), (byte*)parcel.Data + strip * stride); strip += rows; return;
        }
        UnloadImage(parcel); back[arrivingAt] = Smooth(arriving); SetTextureWrap(back[arrivingAt], TextureWrap.Repeat); arrivingAt = -1;
    }
    /// A backdrop that is needed now, finished on the spot if it is still on its way.
    Texture2D Layer(int w, int n)
    {
        int i = (w - 1) * 3 + n; if (back[i].Id != 0) return back[i];
        if (i != arrivingAt)
        {
            Fetch(w); if (coming[i] == null) return Layer(1, n); // Still downloading.
            while (arrivingAt >= 0) Send();
            Receive(i);
        }
        while (arrivingAt >= 0) Send();
        return back[i];
    }
    /// Only the current world's backdrops stay in memory, and on the map its neighbours'.
    void KeepLayers(int w, int around = 0)
    {
#if BROWSER
        around = 0;
#endif
        for (int i = 0; i < 12; i++) if (Math.Abs(i / 3 - (w - 1)) > around && back[i].Id != 0) { UnloadTexture(back[i]); back[i] = default; }
        Fetch(w); for (int k = 1; k <= around; k++) { if (w + k <= 4) Fetch(w + k); if (w - k >= 1) Fetch(w - k); }
    }
    void Backdrop(int w, float cx, float rise, float dim = 1)
    {
        bool once = layers.Id > 0; Span<Vector4> place = stackalloc Vector4[3], tint = stackalloc Vector4[3];
        for (int n = 0; n < 3; n++)
        {
            float k = VH / 704 * (1.06f + n * .05f), par = n switch { 0 => .06f, 1 => .2f, _ => .42f }, span = 1408 * k;
            var c = n == 1 && w == 2 ? new Color(150, 170, 165, 255) : n == 1 && w == 4 ? new Color(205, 180, 190, 255) : White;
            c = Lerp(Color.Black, c, dim); c.A = 255;
            if (once)
            {
                // Where the corners of the view fall on this layer.
                float top = VH * (k / VH * 704 - 1) * (1 - rise); place[n] = new(Snap(cx * par) % span / span, top / (704 * k), VW / span, VH / (704 * k)); tint[n] = ColorNormalize(c); continue;
            }
            DrawTexturePro(Layer(w, n), new Rectangle(Snap(cx * par) % span / span * 2048, 0, VW / span * 2048, 1024), new Rectangle(0, -(VH * (k / VH * 704 - 1)) * (1 - rise), VW, 704 * k), Vector2.Zero, 0, c);
        }
        if (!once) return;
        // All three in one pass. Stacking them cost more than the rest of the frame together.
        var far = Layer(w, 0); Texture2D mid = Layer(w, 1), near = Layer(w, 2); Rlgl.DrawRenderBatchActive(); Rlgl.DisableColorBlend(); BeginShaderMode(layers);
        SetShaderValueV(layers, uPlace, place, ShaderUniformDataType.Vec4, 3); SetShaderValueV(layers, uTint, tint, ShaderUniformDataType.Vec4, 3);
        SetShaderValueTexture(layers, uMid, mid); SetShaderValueTexture(layers, uNear, near);
        DrawTexturePro(far, new Rectangle(0, 0, far.Width, far.Height), new Rectangle(0, 0, VW, VH), Vector2.Zero, 0, White); EndShaderMode(); Rlgl.EnableColorBlend();
    }
    void MoveCamera(float dt, bool cut = false)
    {
        var l = sim.L; float px = Px, py = Py;
        float end = l.Classic ? l.Finish + 460 : l.W * 48;
        look += (Math.Clamp(sim.vx * .2f, -130, 130) - look) * (cut ? 1 : Min(1, dt * 2.2f));
        float tx = px + look - VW * (Demo ? .64f : .43f);
        // Ease into and out of the boss framing.
        bool fight = sim.bossState != Sim.Boss.Asleep && sim.bossHp > 0; arena = cut ? 0 : Math.Clamp(arena + dt * (fight ? .8f : -.8f), 0, 1); float ease = arena * arena * (3 - 2 * arena);
        if (arena > 0) tx += (Math.Clamp(tx, l.ArenaL, Max(l.ArenaL, l.ArenaR - VW)) - tx) * ease;
        tx = Math.Clamp(tx, 0, Max(0, end - VW));
        float ground = l.Bottom(px + sim.vx * .25f), ty = Min(ground - VH, py - VH * .36f);
        ty += (ground - VH - 56 - ty) * ease; // Room for the boss overhead.
        if (cut) { camX = tx; camY = ty; }
        else
        {
            camX += (tx - camX) * Min(1, dt * 11); camY += (ty - camY) * Min(1, dt * (py > camY + VH * .8f ? 12 : 5));
            if (arena <= 0) camX = Math.Clamp(camX, Max(0, px - VW * .7f), Max(0, px - VW * .18f)); camX = Min(camX, Max(0, end - VW));
        }
        shakeT = Max(0, shakeT - dt * 2.6f); float s = set.Shake ? shakeT * shakeT * 22 : 0;
        shakeX = s * Sin(now * 91); shakeY = s * Cos(now * 77);
    }

    void Scene()
    {
        if (screen is Screen.Levels or Screen.Wardrobe) { MenuScene(); return; }
        float keepX = camX, keepY = camY; camX = Snap(camX + shakeX); camY = Snap(camY + shakeY);
        var l = sim.L; float clock = sim.clock + (sim.started ? blend * Sim.Dt : 0);
        float tall = Max(1, l.H * 48 - VH);
        Backdrop(l.World, camX, l.H > 16 ? 1 - Math.Clamp(camY / tall, 0, 1) : 0, 1);
        if (rushMix > 0) SpeedLines();
        float left = camX - 260, right = camX + VW + 260;
        if (l.Classic) CeilingArt();
        Lava(l);
        foreach (var (fx, fy) in l.Fans) if (fx > left && fx < right) FanArt(fx - camX, fy - camY);
        TileArt(l);
        for (int i = 0; i < l.Plats.Count; i++) PlatformArt(l, i, clock);
        if (l.Quirk == Quirk.Dark) Darkness(l);
        foreach (int v in l.Vents) if (v > left && v < right) JetArt(l, v, clock);
        foreach (var z in l.Lasers) if (z.X > left && z.X < right) LaserArt(z, clock);
        foreach (var s in l.Signs) if (s.X > left - 300 && s.X < right + 300) SignArt(s);
        foreach (var (sx, sy) in l.Springs)
            if (sx > left && sx < right)
            {
                float hit = springT > 0 && Abs(springX - sx) < 2 ? Sin(springT * 34) * springT * 1.5f : 0;
                Sprite(Art.Spring, sx - 28 - camX, sy - camY - 50 * (1 + hit), 56, 51 * (1 + hit));
            }
        for (int i = 0; i < l.Flags.Count; i++) if (l.Flags[i].X > left && l.Flags[i].X < right) FlagArt(l.Flags[i].X - camX, l.Flags[i].Y - camY, i <= sim.checkpoint);
        if (l.Finish > left - 200 && l.Finish < right + 200) GateArt(l.Finish - camX, l.FinishY - camY);
        ItemArt(l);
        for (int i = 0; i < l.Foes.Count; i++) if (l.Foes[i].X > left - 1000 && l.Foes[i].X < right + 400) FoeArt(i, clock);
        if (ghost != null && set.Ghost && !ghost.won && ghost.dead <= 0) GhostArt();
        if (l.Boss > 0) BossArt();
        Trail();
        if (sim.dead <= 0) Bun(Px - camX, Py - camY);
        Particles();
        ChaseArt();
        foreach (var p in popups)
        {
            if (p.Life <= 0) continue; float k = p.Life / p.Max, pop = k > .85f ? 1 + (k - .85f) * 5 : 1;
            Label(p.Text, Math.Clamp(p.X - camX, 100, VW - 100), p.Y - camY - (1 - k) * 46, p.Size * pop, Fade(p.Tint, Min(1, k * 3)));
        }
        camX = keepX; camY = keepY;
    }

    float lamp = 420;
    /// Lights out: only the ground around Bun shows. Hazards, enemies and coins are drawn on top and glow on their own.
    void Darkness(Level l)
    {
        float cx = Px - camX + look * .7f, cy = Py - camY - 40, flicker = 1 + .012f * Sin(now * 23) + .01f * Sin(now * 37); var dark = new Color(5, 2, 18, 255);
        Span<(float R, float A)> rings = [(lamp * .5f * flicker, 0), (lamp * .75f * flicker, .34f), (lamp * flicker, .8f), (3000, .8f)]; const int parts = 48;
        float u = (Classic.Rects[43 * 4] + 60f) / atlas.Width, v = (Classic.Rects[43 * 4 + 1] + 60f) / atlas.Height;
        Rlgl.SetTexture(atlas.Id); Rlgl.Begin(DrawMode.Quads); Rlgl.TexCoord2f(u, v);
        for (int k = 0; k < rings.Length - 1; k++)
            for (int i = 0; i < parts; i++)
            {
                float a = i * 2 * PI / parts, b = (i + 1) * 2 * PI / parts;
                void Dot(float angle, (float R, float A) ring) { var c = Fade(dark, ring.A); Rlgl.Color4ub(c.R, c.G, c.B, c.A); Rlgl.Vertex2f(cx + Cos(angle) * ring.R, cy + Sin(angle) * ring.R); }
                Dot(a, rings[k]); Dot(b, rings[k]); Dot(b, rings[k + 1]); Dot(a, rings[k + 1]);
            }
        Rlgl.End(); Rlgl.SetTexture(0);
        // Lava keeps glowing, so a pit can be told from ground in the dark.
        for (int c = (int)(camX / 48) - 1; c < (camX + VW) / 48 + 1; c++) if (l.At(c, l.H - 1) == T.Air) Glow(c * 48 + 24 - camX, l.Lava(c * 48 + 24) - camY + 26, 150 + 14 * Sin(now * 3 + c), Fade(Orange, .5f));
    }

    void SpeedLines()
    {
        BeginBlendMode(BlendMode.Additive);
        for (int i = 0; i < 22; i++)
        {
            float y = (i * 137 + 40) % VH, speed = 900 + i * 83 % 700, x = VW - (now * speed + i * 211) % (VW + 500);
            Box(x, y, 120 + i * 37 % 200, 2 + i % 3, Fade(Hue(i * 40 + now * 90), .32f * rushMix));
        }
        EndBlendMode();
    }

    static readonly int[] stones = [200, 200, 206, 212];
    void Tile(float x, float y, int row, int col, int w, Color tint)
    {
        int h = (int)((uint)(col * 1234557 + row * 748279) * 2654435761u >> 24);
        int id = w == 1 ? h < 6 ? 0 : h < 21 ? 9 + h % 3 : 1 + h % 8 : stones[w - 1] + (h < 14 ? 5 : h % 5);
        Sprite(id, x, y, 48.05f, 48.05f, tint);
    }
    void TileArt(Level l)
    {
        if (l.Tiles.Length == 0) return;
        int a = Math.Max(0, (int)(camX / 48)), b = Math.Min(l.W - 1, (int)((camX + VW) / 48) + 1), t = Math.Max(0, (int)(camY / 48)), u = (int)((camY + VH) / 48) + 1, w = l.World;
        for (int c = a; c <= b; c++)
        {
            int depth = 0;
            for (int r = Math.Max(0, t - 5); r <= u; r++)
            {
                var k = r >= l.H ? l.At(c, l.H - 1) == T.Solid ? T.Solid : T.Air : l.At(c, r);
                if (k is not (T.Solid or T.BeltL or T.BeltR))
                {
                    depth = 0; if (r < t || r >= l.H) continue;
                    float x0 = c * 48 - camX, y0 = r * 48 - camY;
                    if (k == T.Crate && !sim.broken[l.CrateId[r * l.W + c]]) Sprite(Art.Crate0 + (c * 7 + r * 13) % 4, x0, y0, 48, 48);
                    if (k == T.Spike) Sprite(Art.Spike, x0, y0 + 16, 48, 32);
                    continue;
                }
                depth++; if (r < t) continue;
                float x = c * 48 - camX, y = r * 48 - camY;
                float shade = w == 3 ? 1 - Math.Min(depth - 1, 5) * .07f : 1 - Math.Min(depth - 1, 5) * .125f;
                Tile(x, y, r, c, w, new Color((byte)(255 * shade), (byte)(250 * shade), (byte)(255 * Min(1, shade + .07f)), (byte)255));
                bool openL = !Solid(l, c - 1, r), openR = !Solid(l, c + 1, r);
                if (openL) Box(x, y, 3, 48.05f, w == 3 ? Fade(White, .8f) : Fade(Blue, .4f));
                if (openR) Box(x + 44, y, 4, 48.05f, Fade(Ink, .4f));
                if (!Solid(l, c, r + 1) && r + 1 < l.H) Box(x, y + 42, 48.05f, 6, Fade(Ink, .5f));
                if (depth == 1)
                {
                    if (k == T.Solid) Sprite(Art.Cap1 + w - 1, x, y - 1, 48.05f, 20);
                    else
                    {
                        Sprite(Art.Belt, x, y - 1, 48.05f, 20); int d = k == T.BeltR ? 1 : -1;
                        for (int j = 0; j < 2; j++) Sprite(Art.Chevron, x + ((j * 24 + d * sim.clock * 210) % 48 + 48) % 48 - 8, y + 1, 15, 9, null, 0, d < 0);
                    }
                }
            }
        }
        static bool Solid(Level l, int c, int r) => l.At(c, Math.Min(r, l.H - 1)) is T.Solid or T.BeltL or T.BeltR;
    }
    void CeilingArt()
    {
        int block = (int)camX / 48; float cy = 16 - camY;
        for (int i = block; i < block + VW / 48 + 2; i++)
        {
            float sx = i * 48 - camX; int depth = i % 17 > 10 ? 1 : 2;
            for (int j = -1; j < depth; j++) Tile(sx, cy - 20 + j * 48, j + 6, i, 1, White);
            if (i % 9 == 1) Sprite(22, sx, cy + depth * 48 - 20, 166, 52, new Color(146, 139, 247, 145));
        }
    }

    void Lava(Level l)
    {
        int first = (int)camX / 48;
        for (int c = first; c <= first + VW / 48 + 1; c++)
        {
            float bottom = l.Bottom(c * 48 + 1), y = bottom - 83 - camY, x = c * 48 - camX;
            if (y > VH + 40 || !l.Classic && l.At(c, (int)(bottom / 48) - 1) is T.Solid or T.BeltL or T.BeltR) continue;
            if (l.World == 3)
            {
                // Nothing down there but weather.
                for (int j = 0; j < 2; j++) Disc(x + 24 + 9 * Sin(now * .8f + c * 1.7f + j), y + 62 + j * 24 + 5 * Sin(now * 1.3f + c), 44, j == 0 ? new Color(255, 236, 244, 215) : new Color(188, 170, 236, 255));
                if ((c * 7 + (int)(now * 2.4f)) % 23 == 0) { Glow(x, y + 50, 240, Fade(Gold, .5f)); }
                continue;
            }
            int id = 24, i = id * 4, part = (c % 3 + 3) % 3; float wave = 2 * Sin(now * 5 + c * .9f);
            if (c % 3 == 0) Glow(x + 72, y + 46, 266, l.World == 2 ? new Color(40, 255, 150, 110) : new Color(255, 16, 65, 149));
            DrawTexturePro(atlas, new Rectangle(Classic.Rects[i] + part * 144, Classic.Rects[i + 1], 144, 270), new Rectangle(x, y + wave, 48.05f, 90), Vector2.Zero, 0, l.World == 2 ? new Color(120, 255, 130, 255) : White);
            if (y + 88 < VH) Box(x, y + 88 + wave, 48.05f, VH - y, l.World == 2 ? new Color(16, 110, 72, 255) : new Color(29, 127, 147, 255));
        }
    }
    void FanArt(float x, float y)
    {
        BeginBlendMode(BlendMode.Additive);
        for (int i = 0; i < 16; i++)
        {
            float k = (now * .9f + i * .0625f) % 1, w = i % 2 == 0 ? 3 : 2;
            Box(x - 42 + i * 53 % 84, y - 26 - k * 470, w, 58, new Color((byte)160, (byte)240, (byte)255, (byte)(120 * Sin(k * PI))));
        }
        EndBlendMode();
        Sprite(Art.Fan, x - 48, y - 25, 96 * (1 + .015f * Sin(now * 60)), 26);
    }
    void PlatformArt(Level l, int i, float clock)
    {
        var p = l.Plats[i]; var (wx, wy) = sim.PlatPos(i, clock);
        float x = wx - camX, y = wy - camY; if (x > VW || x + p.W < 0 || y > VH + 60 || y < -120) return;
        int n = (int)p.W / 48;
        switch (p.Style)
        {
            case 0 or 4:
                for (int c = 0; c < p.W; c += 48)
                {
                    if (x + c < -48 || x + c > VW) continue;
                    for (int r = 0; r < (p.Style == 4 ? 48 : 760 - (int)wy); r += 48)
                    {
                        float shade = 1 - Math.Min(r / 48, 5) * .1f;
                        Tile(x + c, y + r, r / 48, ((int)p.X + c) / 48, 1, new Color((byte)(255 * shade), (byte)(250 * shade), (byte)(255 * Min(1, shade + .07f)), (byte)255));
                    }
                    Sprite(Art.Cap1, x + c, y - 1, 48.05f, 20);
                }
                break;
            case 1: Sprite(100 + n, x, y, p.W, 108); break;
            case 2: Sprite(110 + n, x, y, p.W, 75); break;
            case 3: Glow(x + p.W * .5f, y + 12, 219, new Color(238, 20, 163, 58)); Sprite(120 + n, x, y, p.W, 72); break;
            case 5:
                for (int c = 0; c < n; c++) Sprite(Art.Slab1_0 + (l.World - 1) * 3 + (n == 1 ? 1 : c == 0 ? 0 : c == n - 1 ? 2 : 1), x + c * 48, y, 48.05f, 60);
                break;
            case 6:
                {
                    float age = sim.crumble[i];
                    if (age >= .7f)
                    {
                        float back = 3.2f - age; if (back < .5f && back > 0) Sprite(Art.Brittle0, x, y, p.W, 46, Fade(White, .5f - back));
                        break;
                    }
                    float jig = age > 0 ? Sin(now * 90) * age * 5 : 0;
                    if (age > .25f) Glow(x + p.W / 2, y + 16, 190, Fade(Orange, age));
                    Sprite(Art.Brittle0 + (age <= 0 ? 0 : age < .3f ? 1 : 2), x + jig, y + age * 5, p.W, 46, null, jig * .5f);
                    break;
                }
            case 7:
                Glow(x + 40, y + 60, 90, Fade(Blue, .4f + .2f * Sin(now * 20))); Glow(x + 104, y + 60, 90, Fade(Blue, .4f + .2f * Cos(now * 21)));
                Sprite(Art.Mover, x, y - 1, 144, 58); break;
        }
    }
    void JetArt(Level l, int v, float clock)
    {
        float x = v - camX, h = sim.Jet(v), phase = Sim.Cycle(clock, v, 2.8f), y = l.Bottom(v) - 50 - camY;
        if (phase is > 1.05f and < 1.75f)
        {
            Glow(x, y - 46, 150, Pink); Label("!", x, y - 66 + 4 * Sin(now * 22), 47, Gold);
        }
        if (h <= 0) return;
        float grow = h / 195;
        Glow(x, y - h * .45f, h * 1.25f + 80, new Color(255, 73, 16, 150));
        (float W, Color C)[] tongues = [(33, new Color(214, 24, 52, 255)), (25, new Color(255, 96, 24, 255)), (16, new Color(255, 200, 52, 255)), (8, new Color(255, 250, 214, 255))];
        for (int layer = 0; layer < 4; layer++)
        {
            float tall = h * (1.06f - layer * .17f); var c = tongues[layer].C;
            for (int i = 0; i < 52; i++)
            {
                float k = i / 51f, belly = Pow(1 - k, .62f) * (.72f + .42f * Sin(Min(1, k * 2.6f) * PI)), r = tongues[layer].W * (belly * (.7f + .3f * grow) + .05f) * Min(1, grow * 3.5f);
                Disc(x + Sin(now * 17 - k * 7 + layer) * 9 * k * grow, y + 12 - tall * k, r, c);
            }
        }
        for (int i = 0; i < 5; i++) { float k = (now * 1.7f + i * .2f) % 1; Disc(x + Sin(i * 9 + now * 3) * 22, y - h * (.5f + k * .75f), 5 * (1 - k), Fade(i % 2 == 0 ? Gold : Orange, grow)); }
    }
    void LaserArt(Laser z, float clock)
    {
        float x = z.X - camX, y = z.Top - camY, b = z.Bottom - camY; int s = sim.LaserState(z.X);
        if (s == 1)
        {
            float a = .35f + .35f * Sin(now * 40);
            Box(x - 1.5f, y + 20, 3, b - y - 20, Fade(Pink, a)); Glow(x, b, 90, Fade(Pink, a)); Glow(x, y + 20, 90, Fade(Pink, a));
        }
        else if (s == 2)
        {
            float w = 15 + 3 * Sin(now * 70);
            BeginBlendMode(BlendMode.Additive);
            DrawRectangleGradientEx(new Rectangle(x - w * 3, y + 20, w * 3, b - y - 20), Fade(Pink, 0), Fade(Pink, 0), Fade(Pink, .55f), Fade(Pink, .55f));
            DrawRectangleGradientEx(new Rectangle(x, y + 20, w * 3, b - y - 20), Fade(Pink, .55f), Fade(Pink, .55f), Fade(Pink, 0), Fade(Pink, 0));
            EndBlendMode();
            Box(x - w, y + 20, w * 2, b - y - 20, new Color(255, 70, 110, 255)); Box(x - w * .45f, y + 20, w * .9f, b - y - 20, new Color(255, 238, 240, 255));
            Glow(x, b, 170, Fade(Pink, .9f)); Star(x, b, 26 + 8 * Sin(now * 50), White, now * 300);
        }
        Sprite(Art.Emitter, x - 26, y - 4, 52, 28);
    }
    void SignArt(Sign s)
    {
        string text = Keys(s.Text); float size = 21, w = Measure(text, size) + 44, x = s.X - camX, y = s.Y - camY - 196 + 3 * Sin(now * 1.7f + s.X);
        Panel(x - w / 2 - 3, y - 23, w + 6, 48, Fade(Blue, .75f), 16); Panel(x - w / 2, y - 20, w, 42, new Color(17, 6, 42, 238), 14);
        Label(text, x, y + 1, size, White);
        Sprite(Art.Arrow, x - 9, y + 22, 18, 18, Fade(Blue, .75f), 90);
    }
    void FlagArt(float x, float y, bool on)
    {
        Sprite(Art.Post, x - 7, y - 122, 14, 122);
        var col = on ? Blue : Gold; if (on) Glow(x, y - 90, 190, Fade(Blue, .4f));
        float rise = on ? 0 : 0;
        for (int i = 0; i < 9; i++)
        {
            float a = Sin(now * 6 - i * .6f) * i * .8f, b = Sin(now * 6 - (i + 1) * .6f) * (i + 1) * .8f;
            float sx = x + 4 + i * 7, top = y - 114 + rise, h = 40 - i * 1.3f;
            DrawTriangle(new(sx, top + a + 2), new(sx, top + a + h), new(sx + 7.4f, top + b + 2), Lerp(col, White, .18f + .18f * Sin(now * 6 - i * .6f)));
            DrawTriangle(new(sx + 7.4f, top + b + 2), new(sx, top + a + h), new(sx + 7.4f, top + b + h - 1), Lerp(col, White, .18f + .18f * Sin(now * 6 - i * .6f)));
        }
        if (on) Star(x + 32, y - 94, 11, White, now * 60);
    }
    void GateArt(float x, float y)
    {
        Glow(x, y - 120, 560, new Color(57, 225, 255, 130));
        BeginBlendMode(BlendMode.Additive);
        for (int i = 0; i < 7; i++) { float k = (now * .5f + i / 7f) % 1; Sprite(Art.Ring, x - 90 * k, y - 105 - 105 * k, 180 * k, 210 * k, Fade(Hue(now * 80 + i * 50), 1 - k)); }
        EndBlendMode();
        Sprite(Art.Gate, x - 100, y - 256, 200, 258);
    }
    void ItemArt(Level l)
    {
        for (int i = 0; i < l.Items.Count; i++)
        {
            var a = l.Items[i]; float x = a.X - camX, y = a.Y - camY; if (x < -80 || x > VW + 80) continue;
            if (sim.taken[i])
            {
                if (a.Kind == ItemKind.Orb) Sprite(Art.Orb, x - 26, y - 26, 52, 52, Fade(White, .16f));
                continue;
            }
            float bob = 4 * Sin(now * 3 + i);
            // Rush pulls treasure towards Bun.
            if (sim.rush > 0 && a.Kind is ItemKind.Coin or ItemKind.Star) { float dx = Px - camX - x, dy = Py - 40 - camY - y, d = Sqrt(dx * dx + dy * dy); if (d < 260) { x += dx * (1 - d / 260) * .7f; y += dy * (1 - d / 260) * .7f; } }
            switch (a.Kind)
            {
                case ItemKind.Coin: { float w = 10 + 41 * Abs(Sin(now * 4 + a.X * .008f)); Sprite(34, x - w / 2, y - 26, w, 52); break; }
                case ItemKind.Star: Glow(x, y, 130, new Color(255, 167, 0, 170)); Star(x, y + bob, 28 + Sin(now * 6) * 3, Gold, 8 * Sin(now * 2)); Star(x, y + bob, 13, White); break;
                case ItemKind.Box: Sprite(26, x - 24, y - 26, 48, 52); break;
                case ItemKind.Orb: Glow(x, y, 120, Fade(Blue, .5f)); Sprite(Art.Orb, x - 26, y - 26 + bob, 52, 52); break;
                case ItemKind.Golden:
                    bool had = (Rec(l).Goldens >> sim.GoldenIndex(i) & 1) != 0;
                    Glow(x, y, 210, Fade(Gold, had ? .25f : .6f)); Sprite(Art.Golden, x - 34, y - 34 + bob, 68, 66, Fade(White, had ? .55f : 1), 7 * Sin(now * 2.2f));
                    if (!had) for (int k = 0; k < 3; k++) Star(x + 44 * Cos(now * 1.6f + k * 2.1f), y + bob + 36 * Sin(now * 1.6f + k * 2.1f), 6 + 3 * Sin(now * 7 + k), White);
                    break;
            }
        }
    }
    void FoeArt(int i, float clock)
    {
        var f = sim.L.Foes[i];
        if (f.Kind == FoeKind.Cannon)
        {
            float x = f.X - camX, y = f.Y - camY, t = (clock + f.X * .0013f) % Sim.ShotPeriod, kickBack = t < .15f ? (1 - t / .15f) * 9 : 0, swell = t > 1.55f ? (t - 1.55f) * .4f : 0;
            Sprite(Art.Cannon, x - 32 + kickBack, y - 34 - swell * 30, 64 * (1 + swell), 58 * (1 + swell));
            if (sim.Shot(i, out float sx, out _)) { Glow(sx - camX, y, 110, Fade(Pink, .6f)); Sprite(Art.Null, sx - camX - 29, y - 17 + 2 * Sin(now * 20), 58, 34); }
            return;
        }
        if (sim.gone[i]) return;
        var (ex, ey) = sim.FoePos(i, clock); ex -= camX; ey -= camY; if (ex < -80 || ex > VW + 80) return;
        if (f.Kind == FoeKind.Drone)
        {
            float flap = Sin(now * 55) * 28;
            Glow(ex, ey, 120, new Color(255, 41, 11, 90));
            Sprite(Art.Wing, ex - 52, ey - 34, 46, 20, null, flap); Sprite(Art.Wing, ex + 6, ey - 34, 46, 20, null, -flap);
            Sprite(Art.Drone, ex - 32, ey - 28, 64, 58, null, 5 * Sin(clock * 3)); return;
        }
        int frame = (int)(clock * 9 + i) & 1;
        Sprite(43, ex - 28, ey + 19, 56, 9, new Color(12, 4, 32, 90));
        Sprite((f.Kind == FoeKind.Spiker ? Art.Spiker0 : Art.Bug0) + frame, ex - 34, ey - 28 - frame * 2, 68, 54, null, 0, sim.FoeRight(i));
    }
    void BossArt()
    {
        var l = sim.L; bool on = sim.bossHp > 0 || sim.bossState == Sim.Boss.Dying && deathT > 0;
        if (!on && sim.bossState != Sim.Boss.Asleep) return;
        // Arena walls light up while the fight is on.
        if (sim.bossState != Sim.Boss.Asleep && sim.bossHp > 0)
            foreach (float wall in new[] { l.ArenaL + 40, l.ArenaR - 40 })
                for (int j = 0; j < 9; j++) { float yy = l.FloorY - 40 - j * 64 - camY; Glow(wall - camX, yy, 130, Fade(Pink, .35f)); Box(wall - camX - 4, yy - 26, 8, 52, Fade(Pink, .6f + .3f * Sin(now * 12 + j))); }
        if (sim.waveT < 1.15f)
            for (int s = -1; s <= 1; s += 2)
            {
                float wx = sim.waveX + s * (sim.BossHalf + 560 * sim.waveT) - camX, k = Min(1, (1.15f - sim.waveT) * 4);
                Glow(wx, l.FloorY - 20 - camY, 130, Fade(Orange, .7f * k)); Sprite(Art.Wave, wx - 28, l.FloorY - 54 * k - camY, 56, 56 * k, null, 0, s < 0);
            }
        foreach (var b in sim.shots)
        {
            if (b.Life <= 0) continue;
            if (b.V == 0) Box(b.X - 2 - camX, b.Y - camY, 4, l.FloorY - b.Y, Fade(Pink, .22f));
            Glow(b.X - camX, b.Y - camY, 100, Fade(Pink, .6f)); Sprite(Art.Null, b.X - 29 - camX, b.Y - 17 - camY, 58, 34, null, 90);
        }
        bool shaky = sim.bossState is Sim.Boss.Tell or Sim.Boss.ChargeTell or Sim.Boss.Dying, open = sim.bossState is Sim.Boss.Stuck or Sim.Boss.Sink;
        float x = sim.bossX - camX + (shaky ? 7 * Sin(now * 80) : 0), y = sim.bossY - camY + (open ? 0 : 5 * Sin(now * 3));
        if (sim.bossState == Sim.Boss.ChargeTell) x -= sim.bossDir * 26 * (1 - Max(0, sim.bossT) / .55f);
        int mood = sim.bossHurt > 0 || sim.bossState == Sim.Boss.Dying ? 2 : shaky || sim.bossHp <= sim.bossMax / 2 ? 1 : 0;
        float sq = sim.bossState == Sim.Boss.Stuck ? .12f * Sin(Min(1, (1.7f - sim.bossT) * 2) * PI) * Exp(-(1.7f - sim.bossT) * 2) : 0;
        var tint = sim.bossHurt > 0 && (int)(now * 24) % 2 == 0 ? new Color(255, 150, 170, 255) : White;
        Glow(x, y - 70, 380, Fade(mood == 1 ? Pink : l.Boss == 1 ? Blue : Pink, .35f));
        float w = l.Boss == 1 ? 200 : 186, h = l.Boss == 1 ? 168 : 156;
        w *= 1 + sq * 1.3f; h *= 1 - sq * 1.5f;
        float lean = sim.bossState == Sim.Boss.Charge ? sim.bossDir * 9 : sim.bossState == Sim.Boss.Hover ? Math.Clamp((sim.x - sim.bossX) * .03f, -8, 8) : open ? 3 * Sin(now * 9) : 0;
        if (l.Boss == 2 && sim.bossState != Sim.Boss.Dying)
        {
            float gl = (int)(now * 14) % 7 == 0 ? 9 : 3;
            Sprite(Art.Seg0 + mood, x - w / 2 - gl, y - h + 8, w, h, Fade(Blue, .5f), lean); Sprite(Art.Seg0 + mood, x - w / 2 + gl, y - h + 8, w, h, Fade(Pink, .5f), lean);
        }
        Sprite((l.Boss == 1 ? Art.Bundler0 : Art.Seg0) + mood, x - w / 2, y - h + 8, w, h, tint, lean);
        if (open && sim.bossHurt <= 0) { for (int k = 0; k < 3; k++) Star(x + 70 * Cos(now * 4 + k * 2.1f), y - h - 6 + 14 * Sin(now * 4 + k * 2.1f), 13, Gold, now * 200); Sprite(Art.Arrow, x - 20, y - h - 78 + 10 * Sin(now * 10), 40, 40, Gold, 90); }
        if (sim.bossState == Sim.Boss.Hover) { float gy = l.FloorY - camY; Disc(x, gy, 0, White); Sprite(43, x - 100, gy - 8, 200, 16, Fade(Ink, .45f)); }
    }
    void ChaseArt()
    {
        if (sim.chaseX == float.MinValue) return;
        float x = sim.chaseX - camX; if (x < -140) { if (x > -700) for (int i = 0; i < 5; i++) Glow(-10, VH * (i + .5f) / 5, 260 * Max(.2f, 1 + x / 700), Fade(Pink, .5f)); return; }
        Box(0, 0, Max(0, x - 30), VH, new Color(18, 2, 20, 255));
        for (int i = 0; i < 26; i++)
        {
            float y = i * 34, j = Sin(now * 13 + i * 2.3f) * 18 + (i * 53 % 31);
            Box(x - 170 - j, y, 150 + j * 2, 33, i % 3 == 0 ? new Color(94, 8, 60, 255) : new Color(46, 4, 44, 255));
            Box(x - 24 + j * .6f, y + 4, 26, 11, i % 2 == 0 ? Pink : Blue); Box(x - 60 + j, y + 19, 40, 8, i % 4 == 0 ? Gold : new Color(177, 16, 90, 255));
        }
        for (int i = 0; i < 6; i++) Glow(x, VH * (i + .5f) / 6, 300, Fade(Pink, .5f));
        // Two hungry eyes follow Bun.
        float eye = Math.Clamp(Py - camY - 60, 140, VH - 120);
        foreach (int s in new[] { -1, 1 }) { Disc(x - 58, eye + s * 42, 30, White); Disc(x - 46, eye + s * 42 + 4, 12, new Color(255, 31, 74, 255)); }
        Label("GC", x - 118, eye, 40, Pink);
    }

    // Bun: a spring for squash and stretch, a cloth headband, and a face for every occasion.
    float squash, squashV, blinkT = 2;
    readonly Vector2[] tail = new Vector2[8], tailOld = new Vector2[8];
    readonly (float X, float Y, float Tilt, bool Face, float Life)[] after = new (float, float, float, bool, float)[14];
    int afterNext; float afterT;
    static readonly Color[] Bands = [new(66, 184, 240, 255), new(255, 82, 103, 255), new(124, 245, 160, 255), new(255, 206, 73, 255), new(186, 120, 255, 255), new(255, 120, 200, 255), new(40, 40, 60, 255), new(255, 255, 255, 255)];
    float Tilt => (sim.face ? 1 : -1) * (sim.grounded ? Sin(sim.walk) * 6 : sim.dashT > 0 ? 14 : Math.Clamp(sim.vy * .012f, -13, 12));
    Color BandColor => sim.rush > 0 ? Hue(now * 400) : set.Band == 8 ? Hue(now * 90) : Bands[set.Band];
    void Bun(float x, float y)
    {
        var s = sim; bool flip = !s.face; int dir = s.face ? 1 : -1;
        float idle = s.grounded && Abs(s.vx) < 30 ? Sin(now * 4) * .025f : 0, sq = Math.Clamp(squash + idle, -.4f, .45f), w = 85 * (1 - sq * .75f), h = 82 * (1 + sq);
        float bob = s.grounded ? Abs(Sin(s.walk)) * 3 : 0, tilt = Tilt; y -= bob;
        if (s.guard > 0 && (int)(now * 18) % 2 == 0) return;
        if (s.rush > 0) { Glow(x, y - 40, 250 + 20 * Sin(now * 20), Fade(Hue(now * 400), .7f)); Star(x, y - 42, 78 + 5 * Sin(now * 24), Fade(Hue(now * 400 + 120), .55f), now * 160); Star(x, y - 42, 66, Fade(Hue(now * 400 + 240), .55f), -now * 200); }
        if (s.grounded) Sprite(43, x - 32, y + bob - 5, 64, 10, new Color(12, 4, 32, 109));
        Ribbon(x, y);
        float spin = won > 0 && !s.grounded ? now * 700 : 0;
        float stride = s.grounded ? Sin(s.walk) : .94f;
        for (int foot = -1; foot <= 1; foot += 2) Sprite(46, x + foot * (16 + stride * 11) - 10, y - 15 - 5 * Max(0, stride * foot) + (s.grounded ? bob : 0), 20, 16);
        float ang = tilt + spin; var c = new Vector2(x, y - h / 2);
        void Part(int id, Color? tint = null) => Sprite(id, c.X - w / 2, c.Y - h / 2, w, h, tint, ang, flip);
        Part(Art.Body); Part(Art.Band, BandColor);
        int face = s.won || won > 0 ? Art.FaceHappy : s.rush > 0 ? Art.FaceStar : s.dashT > 0 || s.slam ? Art.FaceDash : !s.grounded && s.vy < -150 ? Art.FaceUp : !s.grounded && s.vy > 420 ? Art.FaceDown : blinkT < .12f ? Art.FaceBlink : Art.FaceIdle;
        Part(face);
        if (set.Hat > 0) HatArt(set.Hat, c, w / 85, h / 82, ang, flip, dir);
    }
    void HatArt(int hat, Vector2 c, float sx, float sy, float ang, bool flip, int dir)
    {
        float r = ang * PI / 180, ox = dir * 4 * sx, oy = (hat == 8 ? -56 : hat == 6 ? -20 : -40) * sy; float hw = (hat == 6 ? 84 : 62) * sx, hh = (hat == 6 ? 62 : 46) * sy;
        float hx = c.X + ox * Cos(r) - oy * Sin(r), hy = c.Y + ox * Sin(r) + oy * Cos(r);
        Sprite(Art.HatParty + hat - 1, hx - hw / 2, hy - hh / 2, hw, hh, null, ang + (hat == 6 || hat == 8 ? 0 : dir * 6), flip);
    }
    void Ribbon(float x, float y)
    {
        // Two cloth ends, stamped with round dabs so they stay smooth at any size.
        for (int pass = 0; pass < 2; pass++)
            for (int k = 1; k >= 0; k--)
                for (int i = 0; i < (tail.Length - 1) * 14; i++)
                {
                    int n = i / 14; float f = i % 14 / 14f, d = n + f; var p = tail[n] + (tail[n + 1] - tail[n]) * f - new Vector2(camX + k * 2, camY - k * (1.5f + d * 1.3f));
                    float r = 5.6f - d * .34f - k * .5f; if (pass == 0) Disc(p.X, p.Y, r + 1.9f, Ink); else Disc(p.X, p.Y, r, k == 0 ? BandColor : Lerp(BandColor, Color.Black, .2f));
                }
    }
    void AnimateBun(float dt)
    {
        blinkT -= dt; if (blinkT < 0) blinkT = 1.6f + rand.NextSingle() * 2.6f;
        for (float left = dt; left > 0; left -= 1 / 120f)
        {
            float t = Min(left, 1 / 120f); squashV += (-squash * 420 - squashV * 17) * t; squash += squashV * t;
            // The headband trails behind as cloth.
            float dir = sim.face ? 1 : -1; tail[0] = new(Px - dir * 33, Py - 44);
            for (int i = 1; i < tail.Length; i++)
            {
                var v = (tail[i] - tailOld[i]) * .93f; tailOld[i] = tail[i];
                tail[i] += v + new Vector2(-dir * 26 + Sin(now * 9 + i) * 40, 420 + Sin(now * 13 + i * .8f) * 260) * t * t * 1.6f;
            }
            for (int n = 0; n < 3; n++) for (int i = 1; i < tail.Length; i++)
                {
                    var d = tail[i] - tail[i - 1]; float len = d.Length(); if (len > .01f) tail[i] = tail[i - 1] + d / len * Min(len, 8.5f);
                }
        }
        bool fast = sim.dashT > 0 || sim.rush > 0 || Abs(sim.vx) > 640 || sim.slam;
        if ((afterT -= dt) <= 0 && fast && sim.dead <= 0) { after[afterNext++ % after.Length] = (sim.x, sim.y, Tilt, sim.face, .26f); afterT = .022f; }
        for (int i = 0; i < after.Length; i++) after[i].Life -= dt;
    }
    void PlaceTail() { for (int i = 0; i < tail.Length; i++) tail[i] = tailOld[i] = new(sim.x - 33 - i * 6, sim.y - 44); }
    void Trail()
    {
        for (int i = 0; i < after.Length; i++)
        {
            var a = after[i]; if (a.Life <= 0) continue;
            Sprite(Art.Body, a.X - camX - 42.5f, a.Y - camY - 82, 85, 82, Fade(sim.rush > 0 ? Hue(now * 400 - a.Life * 900) : BandColor, a.Life * 1.9f), a.Tilt, !a.Face);
        }
    }
    void GhostArt()
    {
        float x = ghost.prevX + (ghost.x - ghost.prevX) * blend - camX, y = ghost.prevY + (ghost.y - ghost.prevY) * blend - camY;
        if (x < -90 || x > VW + 90) return; var c = new Color(150, 220, 255, 90);
        Sprite(Art.Body, x - 42.5f, y - 82, 85, 82, c, 0, !ghost.face); Sprite(Art.FaceIdle, x - 42.5f, y - 82, 85, 82, c, 0, !ghost.face);
        Label("BEST", x, y - 100, 17, Fade(Blue, .6f));
    }

    // Particles
    struct Bit { public float X, Y, U, V, Life, Max, Size, Spin, Drag, Fall; public byte Kind; public Color Tint; }
    readonly Bit[] bits = new Bit[700]; int bit;
    struct Popup { public string Text; public float X, Y, Life, Max, Size; public Color Tint; }
    readonly Popup[] popups = new Popup[16]; int popup;
    readonly Random rand = new(23);
    float Rnd(float a, float b) => a + (b - a) * rand.NextSingle();
    void Pop(string text, float x, float y, float size, Color c, float life = .9f) => popups[popup++ % popups.Length] = new() { Text = text, X = x, Y = y, Size = size, Tint = c, Life = life, Max = life };
    /// Kinds: 0 puff, 1 star, 2 pixel, 3 ring, 4 glow, 5 shard
    void Emit(byte kind, float x, float y, int n, Color c, float speed = 220, float size = 10, float life = .5f, float fall = 540, float up = 80)
    {
        for (int i = 0; i < n; i++)
        {
            float a = Rnd(0, 2 * PI), v = Rnd(.25f, 1) * speed, t = Rnd(.6f, 1.2f) * life;
            bits[bit++ % bits.Length] = new() { X = x, Y = y, U = Cos(a) * v, V = Sin(a) * v - up, Life = t, Max = t, Size = size * Rnd(.6f, 1.2f), Spin = Rnd(-400, 400), Fall = fall, Drag = 1.6f, Kind = kind, Tint = c };
        }
    }
    void Ring(float x, float y, float size, Color c, float life = .35f) => bits[bit++ % bits.Length] = new() { X = x, Y = y, Life = life, Max = life, Size = size, Kind = 3, Tint = c };
    void MoveParticles(float dt)
    {
        for (int i = 0; i < bits.Length; i++)
        {
            ref var b = ref bits[i]; if (b.Life <= 0) continue;
            b.Life -= dt; b.X += b.U * dt; b.Y += b.V * dt; b.V += b.Fall * dt; b.U *= Exp(-b.Drag * dt); if (b.Fall < 100) b.V *= Exp(-b.Drag * dt);
        }
        // Pop-ups keep up with the run long enough to be read.
        for (int i = 0; i < popups.Length; i++) { popups[i].Life -= dt; popups[i].X += sim.vx * dt * .82f; }
    }
    void Particles()
    {
        for (int pass = 0; pass < 2; pass++)
        {
            if (pass == 1) BeginBlendMode(BlendMode.Additive);
            foreach (var b in bits)
            {
                if (b.Life <= 0 || b.Kind is 3 or 4 or 1 != (pass == 1)) continue;
                float k = b.Life / b.Max, x = b.X - camX, y = b.Y - camY; if (x < -200 || x > VW + 200) continue;
                switch (b.Kind)
                {
                    case 0: Disc(x, y, b.Size * (1.5f - k * .7f), Fade(b.Tint, k * .55f)); break;
                    case 1: Star(x, y, b.Size * k * 1.3f, b.Tint, b.Spin * k); break;
                    case 2: Box(x - b.Size * k / 2, y - b.Size * k / 2, b.Size * k, b.Size * k, b.Tint); break;
                    case 3: { float r = b.Size * (1 - k * k); Sprite(Art.Ring, x - r, y - r, r * 2, r * 2, Fade(b.Tint, k)); break; }
                    case 4: Glow(x, y, b.Size * 4 * k, b.Tint); break;
                    case 5: DrawRectanglePro(new Rectangle(x, y, b.Size, b.Size * .55f), new Vector2(b.Size / 2, b.Size * .27f), b.Spin * (1 - k) * 2, Fade(b.Tint, Min(1, k * 3))); break;
                }
            }
            if (pass == 1) EndBlendMode();
        }
    }
}
