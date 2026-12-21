using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
partial class Game
{
    static readonly Color White = Color.White, Gold = new(255, 217, 66, 255), Pink = new(255, 61, 115, 255), Blue = new(112, 241, 255, 255);
    float scale = 1;
    // Align world coordinates to physical pixels so art stays crisp while scrolling.
    float Snap(float v) => Round(v * scale) / scale;
    void Sprite(int id, float x, float y, float width, float height, Color? color = null, float angle = 0, bool flip = false)
    {
        int i = id * 4;
        DrawTexturePro(sheet, new Rectangle(Atlas[i], Atlas[i + 1], flip ? -Atlas[i + 2] : Atlas[i + 2], Atlas[i + 3]),
            new Rectangle(x + width / 2, y + height / 2, width, height), new Vector2(width / 2, height / 2), angle, color ?? White);
    }
    void Disc(float x, float y, float r, Color col) => Sprite(43, x - r, y - r, r * 2, r * 2, col);
    void Glow(float x, float y, float size, Color col) => Sprite(42, x - size / 2, y - size / 2, size, size, col);
    const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ!?+.-/";
    // Outline widths at a 66px font size. Keep the HUD digits tabular.
    static ReadOnlySpan<byte> Widths => [54, 38, 46, 46, 52, 44, 49, 46, 50, 48, 57, 50, 49, 51, 43, 42, 52, 52, 42, 43, 53, 41, 69, 52, 58, 48, 58, 50, 47, 48, 53, 58, 76, 59, 58, 49, 28, 45, 50, 28, 46, 54];
    static float Advance(char ch)
    {
        int i = Alphabet.IndexOf(ch);
        return i < 0 ? .38f : (Widths[i] + 3) / 65f;
    }
    void Letter(char ch, float x, float y, float size, Color col)
    {
        int index = Alphabet.IndexOf(ch);
        if (index >= 0) Sprite(48 + index, Snap(x - size * 40 / 65), Snap(y - size * 35 / 60),
            size * 80 / 65, size * 72 / 60, col);
    }
    void Label(string s, float x, float y, float size, Color? col = null)
    {
        float units = 0;
        foreach (char ch in s) units += Advance(ch);
        x -= units * size / 2;
        foreach (char ch in s)
        {
            float width = Advance(ch) * size;
            Letter(ch, x + width / 2, y, size, col ?? White);
            x += width;
        }
    }
    void Number(int n, int digits, float x, float y)
    {
        for (int i = digits - 1; i >= 0; i--) { Letter((char)('0' + n % 10), x + i * 34, y, 40, White); n /= 10; }
    }
    void Tile(float x, float y, int row, int col)
    {
        int h = (int)((uint)(col * 1234557 + row * 748279) * 2654435761u >> 24);
        int id = h < 6 ? 0 : h < 21 ? 9 + h % 3 : 1 + h % 8;
        // The slight overlap hides rounding gaps at fractional window scales.
        Sprite(id, x, y, 48.05f, 48.05f);
    }
    void Star(float x, float y, float r, Color col) => Sprite(44, x - r, y - r, r * 2, r * 2, col);
    void PlatformArt(Platform p, float cam)
    {
        float sx = p.X - cam; int sy = p.Y;
        if (sx > 1280 || sx + p.W < 0) return;
        switch (p.Kind)
        {
            case 0:
            case 4:
                for (int i = 0; i < p.W; i += 48)
                {
                    if (sx + i < -48 || sx + i > 1280) continue;
                    for (int j = 0; j < (p.Kind == 4 ? 48 : 704 - sy); j += 48)
                        Tile(sx + i, sy + j, j / 48, (p.X + i) / 48);
                }
                break;
            case 1: Sprite(100 + p.W / 48, sx, sy, p.W, 108); break;
            case 2: Sprite(110 + p.W / 48, sx, sy, p.W, 75); break;
            case 3:
                Glow(sx + p.W * .5f, sy + 12, 219, new Color(238, 20, 163, 58));
                Sprite(120 + p.W / 48, sx, sy, p.W, 72); break;
        }
    }
    void World()
    {
        float cam = Snap(camera);
        int block = (int)cam / 48, lava = (int)cam / 144;
        Color sky = checkpoint switch { 0 => new Color(164, 240, 255, 255), 1 => new Color(207, 200, 255, 255), 2 => new Color(255, 165, 184, 255), _ => White };
        DrawTexturePro(bg, new Rectangle(Snap(cam * .27f) % 1536 * bg.Width / 1536, 0, 1280f / 1536 * bg.Width, bg.Height),
            new Rectangle(0, 0, 1280, 704), Vector2.Zero, 0, sky);
        for (int i = block; i < block + 28; i++)
        {
            float sx = i * 48 - cam;
            int depth = i % 17 > 10 ? 1 : 2;
            for (int j = 0; j < depth; j++) Tile(sx, -4 + j * 48, j + 6, i);
            if (i % 9 == 1) Sprite(22, sx, depth * 48 - 4, 166, 52, new Color(146, 139, 247, 145));
        }
        for (int i = lava; i <= lava + 10; i++)
        {
            float sx = i * 144 - cam;
            Glow(sx + 72, 667, 266, new Color(255, 16, 65, 149));
            Sprite(24, sx, 621 + 2 * Sin(clock * 9), 144.05f, 90);
        }
        foreach (var p in floors) PlatformArt(p, cam);
        foreach (int v in vents)
        {
            float sx = v - cam; if (sx < -40 || sx > 1320) continue;
            float h = Jet(v), phase = (clock + v * .0017f) % 2.8f;
            if (phase > 1.05f && phase < 1.75f)
            {
                Glow(sx, 624, 128, Pink); Label("!", sx, 602 + 4 * Sin(clock * 22), 47, Gold);
            }
            if (h > 0)
            {
                Glow(sx, 665 - h, 128, new Color(255, 73, 16, 170));
                for (int i = 0; i < 9; i++)
                {
                    float k = i / 9f, cx = sx + 4 * Sin(clock * 27 + i), cy = 666 - h * (1 - k);
                    Disc(cx, cy, 16 - k * 9, new Color(255, 65, 29, 235));
                    Disc(cx, cy + 3, 10 - k * 6, Gold);
                }
            }
        }
        for (int i = 0; i < flags.Count; i++)
        {
            var f = flags[i]; float sx = f.X - cam; if (sx < -100 || sx > 1340) continue;
            Sprite(27, sx - 48, f.Y - 94, 96, 94);
            Color col = i <= checkpoint ? Blue : Gold;
            DrawRectangleRec(new Rectangle(sx - 3, f.Y - 166, 5, 78), col);
            float wave = Sin(clock * 5) * 5;
            // Rotate around the pole so only the tip waves.
            float turn = wave * PI / 324;
            Sprite(45, sx - 27 + 27 * Cos(turn), f.Y - 166 + 27 * Sin(turn), 54, 38, col, wave / 1.8f);
        }
        float end = Finish - cam;
        if (end < 1400)
        {
            Glow(end, 400, 450, new Color(57, 225, 255, 185));
            for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) DrawRectangleRec(new Rectangle(end + j * 18, 310 + i * 18, 18, 18), (i + j) % 2 == 0 ? White : Color.Black);
            Label("FINISH", end, 260, 39, Gold);
        }
        for (int i = 0; i < items.Count; i++)
        {
            var a = items[i]; float sx = a.X - cam, sy = a.Y;
            if (used[i] || sx < -60 || sx > 1340) continue;
            if (a.Kind == 2)
            {
                sy = Drone(a); Glow(sx, sy, 111, new Color(255, 41, 11, 105)); Sprite(33, sx - 29, sy - 30, 57, 60);
            }
            else if (a.Kind == 3) Sprite(26, sx - 24, sy - 26, 48, 52);
            else if (a.Kind == 1)
            {
                Glow(sx, sy, 105, new Color(255, 167, 0, 160)); Star(sx, sy, 24 + Sin(clock * 6) * 3, Gold); Star(sx, sy, 12, White);
            }
            else
            {
                float w = 12 + 39 * Abs(Sin(clock * 5 + i * .4f));
                Sprite(34, sx - w / 2, sy - 26, w, 52);
            }
        }
        foreach (var s in sparks)
        {
            if (s.Life <= 0) continue; float r = s.Life / s.Max;
            if (s.Kind == 0) Disc(s.X - cam, s.Y, 17 * r, new Color(224, 203, 251, (int)(82 * r)));
            else Star(s.X - cam, s.Y, r * 10, s.Kind == 1 ? Gold : Pink);
        }
        if (freeze <= 0)
        {
            float sx = Snap(x - cam), sy = y + (grounded ? 2 * Sin(clock * 5) - Abs(Sin(walk)) * 3 : 0);
            float tilt = (face ? 1 : -1) * (grounded ? Sin(walk) * 6 : Math.Clamp(vy * .012f, -13, 12));
            if (grounded) Sprite(43, sx - 32, y - 5, 64, 10, new Color(12, 4, 32, 109));
            float stride = grounded ? Sin(walk) : .94f;
            for (int foot = -1; foot <= 1; foot += 2)
            {
                float fx = sx + foot * (16 + stride * 11), fy = sy - 7 - 5 * Max(0, stride * foot);
                Sprite(46, fx - 10, fy - 8, 20, 16);
            }
            Sprite(100, sx - 42.5f, sy - 82, 85, 82, White, tilt, !face);
        }
    }
    void Hud()
    {
        Sprite(39, 30, 19, 63, 65); Number(lives, 2, 111, 53);
        Sprite(34, 181, 21, 62, 61); Number(coins, 2, 266, 53);
        Sprite(36, 480, 16, 267, 71); Sprite(40, 756, 28, 127, 54);
        Number(Math.Max(0, (int)Ceiling(time)), 3, 917, 53); Number(score, 6, 1062, 53);
        if (!started && !paused && checkpoint < 0)
        {
            DrawRectangle(235, 582, 810, 58, new Color(15, 3, 34, 215));
            Label("A/D   MOVE       SPACE   JUMP       P   PAUSE", 640, 610, 24);
            if (saved != null) Label($"C   CONTINUE FROM FLAG {saved.Flag + 1}", 640, 547, 27, Gold);
        }
        if (!started && checkpoint >= 0) Label("MOVE TO RESUME", 640, 610, 26, Blue);
        if (saveFailed) Label("SAVE UNAVAILABLE", 190, 124, 22, Pink);
        if (voiceHint > 0 && !paused) Label(commentary ? "VOICE ON" : "VOICE OFF", 1100, 127, 26, Blue);
        if (toast > 0) Label(notice == 1 ? "+1 LIFE" : "CHECKPOINT", 640, 133, 32, Blue);
        if (paused || over || won)
        {
            DrawRectangle(0, 0, 1280, 704, new Color(11, 2, 28, 191));
            Sprite(36, 440, 120, 400, 106);
            Label(paused ? "PAUSED" : won ? "COURSE CLEAR!" : "GAME OVER", 640, 308, 64, won ? Gold : Blue);
            if (best > 0) Label($"BEST  {best:D6}", 640, 605, 26, Blue);
            if (paused)
            {
                Label("ARROWS OR A/D   MOVE     HOLD SPACE   HIGH JUMP", 640, 394, 25);
                Label("DOWN + JUMP   DROP     M   SOUND     F11   FULLSCREEN", 640, 441, 23);
                Label(commentary ? "V   VOICE ON" : "V   VOICE OFF", 640, 483, 24, Blue);
                Label("P   RESUME      R   RESTART", 640, 530, 31, Gold);
            }
            else
            {
                Number(score, 6, 554, 402); Label("ENTER   RUN AGAIN", 640, 511, 34, Gold);
            }
        }
    }
    void Render()
    {
        // Draw at the window's physical resolution. Game coordinates remain 1280 x 704.
        float w = GetScreenWidth(), h = GetScreenHeight();
        scale = Min(w / 1280, h / 704);
        BeginDrawing();
        ClearBackground(Color.Black);
        BeginMode2D(new Camera2D { Zoom = scale, Offset = new Vector2(Round((w - 1280 * scale) / 2), Round((h - 704 * scale) / 2)) });
        World();
        Hud();
        EndMode2D();
        // Sprites overhang the playfield, so cover the letterbox last.
        int left = (int)Round((w - 1280 * scale) / 2), top = (int)Round((h - 704 * scale) / 2);
        if (left > 0) { DrawRectangle(0, 0, left, (int)h, Color.Black); DrawRectangle((int)w - left, 0, left, (int)h, Color.Black); }
        if (top > 0) { DrawRectangle(0, 0, (int)w, top, Color.Black); DrawRectangle(0, (int)h - top, (int)w, top, Color.Black); }
        EndDrawing();
    }
}
