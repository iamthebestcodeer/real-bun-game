using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
partial class Game
{
    static readonly Color White = Color.White, Gold = new(255, 217, 66, 255), Pink = new(255, 61, 115, 255), Blue = new(112, 241, 255, 255);
    void Sprite(int id, float x, float y, int w, int h, float width = 0, float height = 0, Color? color = null, float angle = 0, bool flip = false)
    {
        if (width == 0) width = w; if (height == 0) height = h;
        DrawTexturePro(sheet, new Rectangle(id % 16 * 96 + .5f, id / 16 * 96 + .5f, (flip ? -1 : 1) * (w - 1), h - 1),
            new Rectangle(x + width / 2, y + height / 2, width, height), new Vector2(width / 2, height / 2), angle, color ?? White);
    }
    void Glow(float x, float y, float size, Color col) => Sprite(42, x - size / 2, y - size / 2, 96, 96, size, size, col);
    const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ!?+.-/";
    // Measured outline widths in the 96px atlas cells. Keep the HUD digits tabular.
    static ReadOnlySpan<byte> Widths => [54, 38, 46, 46, 52, 44, 49, 46, 50, 48, 57, 50, 49, 51, 43, 42, 52, 52, 42, 43, 53, 41, 69, 52, 58, 48, 58, 50, 47, 48, 53, 58, 76, 59, 58, 49, 28, 45, 50, 28, 46, 54];
    static float Advance(char ch)
    {
        int i = Alphabet.IndexOf(ch);
        return i < 0 ? .38f : (Widths[i] + 3) / 65f;
    }
    void Letter(char ch, float x, float y, float size, Color col)
    {
        int index = Alphabet.IndexOf(ch);
        if (index >= 0) Sprite(48 + index, Round(x - size * 48 / 65), Round(y - size * 39 / 60),
            96, 84, size * 96 / 65, size * 84 / 60, col);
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
    void Tile(int x, int y, int row, int col)
    {
        int h = (int)((uint)(col * 1234557 + row * 748279) * 2654435761u >> 24);
        int id = h < 6 ? 0 : h < 21 ? 9 + h % 3 : 1 + h % 8;
        Sprite(id, x, y, 48, 48);
    }
    void Star(float x, float y, float r, Color col)
    {
        DrawTriangle(new(x, y - r), new(x - r * .35f, y), new(x + r * .35f, y), col);
        DrawTriangle(new(x, y + r), new(x + r * .35f, y), new(x - r * .35f, y), col);
        DrawTriangle(new(x - r, y), new(x, y + r * .4f), new(x, y - r * .4f), col);
        DrawTriangle(new(x + r, y), new(x, y - r * .4f), new(x, y + r * .4f), col);
    }
    void PlatformArt(Platform p, int cam)
    {
        int sx = p.X - cam, sy = p.Y;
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
            case 1: Sprite(96, sx, sy, 336, 114, p.W, 108); break;
            case 2:
                Sprite(22, sx + 12, sy + 20, 192, 56, p.W - 24, 55);
                Sprite(12, sx, sy, 384, 22, p.W, 23); break;
            case 3:
                Glow(sx + p.W * .5f, sy + 12, 219, new Color(238, 20, 163, 58));
                Sprite(20, sx, sy, 144, 72, p.W, 72); break;
        }
    }
    void World()
    {
        int cam = (int)Round(camera), offset = (int)(cam * .27f) % 1536;
        Color sky = checkpoint switch { 0 => new Color(164, 240, 255, 255), 1 => new Color(207, 200, 255, 255), 2 => new Color(255, 165, 184, 255), _ => White };
        DrawTexture(bg, -offset, 0, sky);
        if (offset > 256) DrawTexture(bg, 1536 - offset, 0, sky);
        for (int i = cam / 48; i < cam / 48 + 28; i++)
        {
            int sx = i * 48 - cam;
            int depth = i % 17 > 10 ? 1 : 2;
            for (int j = 0; j < depth; j++) Tile(sx, -4 + j * 48, j + 6, i);
            if (i % 9 == 1) Sprite(22, sx, depth * 48 - 4, 192, 56, 166, 52, new Color(146, 139, 247, 145));
        }
        for (int i = cam / 144; i <= cam / 144 + 10; i++)
        {
            int sx = i * 144 - cam;
            Glow(sx + 72, 667, 266, new Color(255, 16, 65, 149));
            Sprite(24, sx, 621 + 2 * Sin(clock * 9 + i), 144, 90);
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
                    float k = i / 9f; int cx = (int)(sx + 4 * Sin(clock * 27 + i)), cy = (int)(666 - h * (1 - k));
                    DrawCircle(cx, cy, 16 - k * 9, new Color(255, 65, 29, 235));
                    DrawCircle(cx, cy + 3, 10 - k * 6, Gold);
                }
            }
        }
        for (int i = 0; i < flags.Count; i++)
        {
            var f = flags[i]; int sx = f.X - cam; if (sx < -100 || sx > 1340) continue;
            Sprite(27, sx - 48, f.Y - 94, 96, 94);
            Color col = i <= checkpoint ? Blue : Gold;
            DrawRectangle(sx - 3, f.Y - 166, 5, 78, col);
            DrawTriangle(new(sx, f.Y - 166), new(sx, f.Y - 128), new(sx + 54, f.Y - 147 + Sin(clock * 5) * 5), col);
        }
        int end = Finish - cam;
        if (end < 1400)
        {
            Glow(end, 400, 450, new Color(57, 225, 255, 185));
            for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) DrawRectangle(end + j * 18, 310 + i * 18, 18, 18, (i + j) % 2 == 0 ? White : Color.Black);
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
                Sprite(34, sx - w / 2, sy - 26, 62, 61, w, 52);
            }
        }
        foreach (var s in sparks)
        {
            if (s.Life <= 0) continue; float r = s.Life / s.Max;
            if (s.Kind == 0) DrawCircle((int)(s.X - cam), (int)s.Y, 17 * r, new Color(224, 203, 251, (int)(82 * r)));
            else Star(s.X - cam, s.Y, r * 10, s.Kind == 1 ? Gold : Pink);
        }
        if (freeze <= 0)
        {
            float sx = x - cam, sy = y + (grounded ? 2 * Sin(clock * 5) - Abs(Sin(walk)) * 3 : 0);
            float tilt = (face ? 1 : -1) * (grounded ? Sin(walk) * 6 : Math.Clamp(vy * .012f, -13, 12));
            if (grounded) DrawEllipse((int)sx, (int)y, 32, 5, new Color(12, 4, 32, 109));
            float stride = grounded ? Sin(walk) : .94f;
            for (int foot = -1; foot <= 1; foot += 2)
            {
                int fx = (int)(sx + foot * (16 + stride * 11)), fy = (int)(sy - 6 - 5 * Max(0, stride * foot));
                DrawEllipse(fx, fy, 9, 7, new Color(246, 226, 217, 255));
                DrawEllipse(fx, fy - 2, 8, 5, new Color(255, 250, 239, 255));
            }
            Sprite(100, sx - 43, sy - 82, 85, 82, 85, 82, White, tilt, !face);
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
            Sprite(36, 440, 120, 267, 71, 400, 106);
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
        if (GetScreenWidth() == 1280 && GetScreenHeight() == 704)
        {
            BeginDrawing(); World(); Hud(); EndDrawing(); return;
        }
        BeginTextureMode(target); ClearBackground(Color.Black); World(); Hud(); EndTextureMode();
        BeginDrawing(); ClearBackground(Color.Black);
        float w = GetScreenWidth(), h = GetScreenHeight(), s = Min(w / 1280, h / 704);
        DrawTexturePro(target.Texture, new Rectangle(0, 0, 1280, -704), new Rectangle((w - 1280 * s) / 2, (h - 704 * s) / 2, 1280 * s, 704 * s), Vector2.Zero, 0, White);
        EndDrawing();
    }
}
