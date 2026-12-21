using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;
using static System.MathF;
partial class Game
{
    static readonly Color White = Color.White, Gold = new(255, 217, 66, 255), Pink = new(255, 61, 115, 255), Blue = new(112, 241, 255, 255),
        Mint = new(124, 245, 160, 255), Dim = new(190, 178, 226, 255), Ink = new(15, 5, 32, 255), Orange = new(255, 150, 50, 255);
    static readonly Color[] TierColor = [Dim, Mint, Blue, Gold, Orange, Pink];
    /// One texture holds sheet.png and, below it, world.png. Nearly everything can then be drawn without changing textures.
    Texture2D atlas; const int Below = 2048;
    /// Logical size of the visible area. Height is 704 on wide screens; width is 1280 on tall ones.
    float scale = 1, VW = 1280, VH = 704;
    float Snap(float v) => Round(v * scale) / scale;
    static Color Fade(Color c, float a) => new(c.R, c.G, c.B, (byte)Math.Clamp(c.A * a, 0, 255));
    static Color Lerp(Color a, Color b, float k) => new((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k), (byte)(a.A + (b.A - a.A) * k));
    static Color Hue(float h) => ColorFromHSV((h % 360 + 360) % 360, .62f, 1);
    /// Ids below 200 are in sheet.png, the rest in world.png.
    void Sprite(int id, float x, float y, float w, float h, Color? color = null, float angle = 0, bool flip = false)
    {
        var rects = id < 200 ? Classic.Rects : Art.Rects; int i = (id < 200 ? id : id - 200) * 4;
        DrawTexturePro(atlas, new Rectangle(rects[i], rects[i + 1] + (id < 200 ? 0 : Below), flip ? -rects[i + 2] : rects[i + 2], rects[i + 3]),
            new Rectangle(x + w / 2, y + h / 2, w, h), new Vector2(w / 2, h / 2), angle, color ?? White);
    }
    /// Draws a sprite at its natural size, centred.
    void Center(int id, float x, float y, float size = 1, Color? color = null, float angle = 0, bool flip = false)
    {
        var rects = id < 200 ? Classic.Rects : Art.Rects; int i = (id < 200 ? id : id - 200) * 4;
        float w = rects[i + 2] / 3f * size, h = rects[i + 3] / 3f * size;
        Sprite(id, x - w / 2, y - h / 2, w, h, color, angle, flip);
    }
    void Disc(float x, float y, float r, Color col) => Sprite(43, x - r, y - r, r * 2, r * 2, col);
    void Glow(float x, float y, float size, Color col) => Sprite(42, x - size / 2, y - size / 2, size, size, col);
    void Star(float x, float y, float r, Color col, float angle = 0) => Sprite(44, x - r, y - r, r * 2, r * 2, col, angle);
    void Box(float x, float y, float w, float h, Color col) => DrawRectangleRec(new Rectangle(x, y, w, h), col);
    /// Rounded panel from nine slices of one sprite.
    void Panel(float x, float y, float w, float h, Color col, float r = 20)
    {
        int i = (Art.Panel - 200) * 4; float sx = Art.Rects[i] + 6, sy = Art.Rects[i + 1] + Below + 6; const float s = 54, m = 96, thin = 8;
        r = Min(r, Min(w, h) / 2);
        for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++)
            {
                float dw = a == 1 ? w - 2 * r : r, dh = b == 1 ? h - 2 * r : r; if (dw <= 0 || dh <= 0) continue;
                DrawTexturePro(atlas, new Rectangle(sx + (a == 0 ? 0 : a == 1 ? s + m / 2 : s + m), sy + (b == 0 ? 0 : b == 1 ? s + m / 2 : s + m), a == 1 ? thin : s, b == 1 ? thin : s),
                    new Rectangle(x + (a == 0 ? 0 : a == 1 ? r : w - r), y + (b == 0 ? 0 : b == 1 ? r : h - r), dw, dh), Vector2.Zero, 0, col);
            }
    }

    const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ!?+.-/";
    // Outline widths at a 66px font size. Digits are tabular in Number.
    static ReadOnlySpan<byte> Widths => [54, 38, 46, 46, 52, 44, 49, 46, 50, 48, 57, 50, 49, 51, 43, 42, 52, 52, 42, 43, 53, 41, 69, 52, 58, 48, 58, 50, 47, 48, 53, 58, 76, 59, 58, 49, 28, 45, 50, 28, 46, 54];
    static float Advance(char ch)
    {
        int i = Alphabet.IndexOf(ch); if (i >= 0) return (Widths[i] - 3) / 65f;
        i = Art.Glyphs.IndexOf(ch); return i >= 0 ? (Art.GlyphWidths[i] - 3) / 65f : .3f;
    }
    void Letter(char ch, float x, float y, float size, Color col)
    {
        int i = Alphabet.IndexOf(ch), id = i >= 0 ? 48 + i : Art.Glyphs.IndexOf(ch) is >= 0 and var g ? Art.Glyph0 + g : -1;
        if (id >= 0) Sprite(id, Snap(x - size * 40 / 65), Snap(y - size * 35 / 60), size * 80 / 65, size * 72 / 60, col);
    }
    static float Measure(string s, float size) { float n = 0; foreach (char ch in s) n += Advance(ch); return n * size; }
    void Left(string s, float x, float y, float size, Color? col = null)
    {
        foreach (char ch in s) { float w = Advance(ch) * size; Letter(ch, x + w / 2, y, size, col ?? White); x += w; }
    }
    void Label(string s, float x, float y, float size, Color? col = null) => Left(s, x - Measure(s, size) / 2, y, size, col);
    void RightLabel(string s, float x, float y, float size, Color? col = null) => Left(s, x - Measure(s, size), y, size, col);
    /// Shrinks text that would be wider than the space it has.
    void Fit(string s, float x, float y, float size, float width, Color? col = null) => Label(s, x, y, Min(size, size * width / Max(1, Measure(s, size))), col);
    void Digits(string s, float x, float y, float size, Color? col = null)
    {
        foreach (char ch in s) { float w = (char.IsDigit(ch) ? .7f : .36f) * size; Letter(ch, x + w / 2, y, size, col ?? White); x += w; }
    }
    static float DigitsWidth(string s, float size) => s.Sum(ch => (char.IsDigit(ch) ? .7f : .36f) * size);
    static string Clock(float t) => t >= 60 ? $"{(int)t / 60}:{(int)t % 60:D2}.{(int)(t * 100) % 100:D2}" : $"{(int)t}.{(int)(t * 100) % 100:D2}";

    // Glow pass: bright, colourful pixels bleed light. White Bun and clouds stay crisp.
    Shader bright, blur, grade, layers;
    RenderTexture2D scene, half, half2;
    int uDir, uKick, uGlow, uBloom, uRush, uTime, uPlace, uTint, uMid, uNear;
    bool post;
    float kick;
#if BROWSER
    const string Head = "#version 100\nprecision mediump float;\nvarying vec2 fragTexCoord;\nvarying vec4 fragColor;\nuniform sampler2D texture0;\n#define T texture2D\n#define O gl_FragColor\n";
#else
    const string Head = "#version 330\nin vec2 fragTexCoord;\nin vec4 fragColor;\nuniform sampler2D texture0;\nout vec4 O;\n#define T texture\n";
#endif
#if BROWSER
    const string VertexHead = "#version 100\nattribute vec3 vertexPosition;\nattribute vec2 vertexTexCoord;\n#define V varying\n", LayerHead = "#version 100\nprecision highp float;\n#define V varying\n#define T texture2D\n#define O gl_FragColor\n";
#else
    const string VertexHead = "#version 330\nin vec3 vertexPosition;\nin vec2 vertexTexCoord;\n#define V out\n", LayerHead = "#version 330\nout vec4 O;\n#define V in\n#define T texture\n";
#endif
    void LoadPost()
    {
        layers = LoadShaderFromMemory(VertexHead + """
            uniform mat4 mvp; uniform vec4 place[3]; V vec2 a; V vec2 b; V vec2 c;
            void main(){ vec2 u=vertexTexCoord; a=place[0].xy+u*place[0].zw; b=place[1].xy+u*place[1].zw; c=place[2].xy+u*place[2].zw; gl_Position=mvp*vec4(vertexPosition,1.); }
            """, LayerHead + """
            uniform sampler2D texture0; uniform sampler2D middle; uniform sampler2D near; uniform vec4 tint[3]; V vec2 a; V vec2 b; V vec2 c;
            void main(){ vec4 m=T(middle,b), n=T(near,c); vec3 p=T(texture0,a).rgb*tint[0].rgb; p=mix(p,m.rgb*tint[1].rgb,m.a); O=vec4(mix(p,n.rgb*tint[2].rgb,n.a),1.); }
            """);
        if (layers.Id == Rlgl.GetShaderIdDefault()) layers = default;
        uPlace = GetShaderLocation(layers, "place"); uTint = GetShaderLocation(layers, "tint"); uMid = GetShaderLocation(layers, "middle"); uNear = GetShaderLocation(layers, "near");
        bright = LoadShaderFromMemory(null, Head + """
            void main(){ vec3 c=T(texture0,fragTexCoord).rgb; float hi=max(c.r,max(c.g,c.b)), lo=min(c.r,min(c.g,c.b)); float sat=(hi-lo)/max(hi,.001);
            O=vec4(c*smoothstep(.55,1.,hi)*(.12+.88*sat),1.); }
            """);
        blur = LoadShaderFromMemory(null, Head + """
            uniform vec2 dir;
            void main(){ vec2 u=fragTexCoord; vec3 c=T(texture0,u).rgb*.227; c+=(T(texture0,u+dir*1.385).rgb+T(texture0,u-dir*1.385).rgb)*.316;
            c+=(T(texture0,u+dir*3.231).rgb+T(texture0,u-dir*3.231).rgb)*.0703; O=vec4(c,1.); }
            """);
        grade = LoadShaderFromMemory(null, Head + """
            uniform sampler2D bloom; uniform float kick; uniform float glow; uniform float rush; uniform float time;
            void main(){ vec2 u=fragTexCoord, d=u-.5; float k=kick*.012+rush*.0016; vec3 c=T(texture0,u).rgb; if(k>0.){ c.r=T(texture0,u+d*k).r; c.b=T(texture0,u-d*k).b; }
            c+=T(bloom,u).rgb*glow; float v=dot(d,d); c*=1.-v*.42; c+=rush*v*.55*(.5+.5*cos(time*5.+vec3(0.,2.1,4.2)+u.x*5.));
            float g=dot(c,vec3(.3,.59,.11)); c=mix(vec3(g),c,1.06); O=vec4(c,1.); }
            """);
        post = bright.Id > 0 && blur.Id > 0 && grade.Id > 0 && bright.Id != Rlgl.GetShaderIdDefault() && blur.Id != Rlgl.GetShaderIdDefault() && grade.Id != Rlgl.GetShaderIdDefault();
        if (!post) return;
        uDir = GetShaderLocation(blur, "dir"); uBloom = GetShaderLocation(grade, "bloom"); uKick = GetShaderLocation(grade, "kick");
        uGlow = GetShaderLocation(grade, "glow"); uRush = GetShaderLocation(grade, "rush"); uTime = GetShaderLocation(grade, "time");
    }
    static RenderTexture2D Target(int w, int h) { var t = LoadRenderTexture(w, h); SetTextureFilter(t.Texture, TextureFilter.Bilinear); SetTextureWrap(t.Texture, TextureWrap.Clamp); return t; }
    static void Blit(RenderTexture2D from, float w, float h) =>
        DrawTexturePro(from.Texture, new Rectangle(0, 0, from.Texture.Width, -from.Texture.Height), new Rectangle(0, 0, w, h), Vector2.Zero, 0, Color.White);

    void Render(RenderTexture2D? into = null)
    {
        int w = into?.Texture.Width ?? GetScreenWidth(), h = into?.Texture.Height ?? GetScreenHeight();
        scale = Min(w / 1280f, h / 704f);
        VW = Min(1700, w / scale); VH = Min(860, h / scale);
        float left = Round((w - VW * scale) / 2), top = Round((h - VH * scale) / 2);
        var view = new Camera2D { Zoom = scale, Offset = new Vector2(left, top) };
        bool fancy = post && set.Glow;
        if (fancy)
        {
            if (scene.Texture.Width != w || scene.Texture.Height != h)
            {
                if (scene.Id != 0) { UnloadRenderTexture(scene); UnloadRenderTexture(half); UnloadRenderTexture(half2); }
                scene = Target(w, h); half = Target(Math.Max(1, w / 5), Math.Max(1, h / 5)); half2 = Target(half.Texture.Width, half.Texture.Height);
            }
            BeginTextureMode(scene); ClearBackground(Color.Black); BeginMode2D(view); Scene(); EndMode2D(); EndTextureMode();
            // These passes replace every pixel, so there is nothing to blend with.
            int bw = half.Texture.Width, bh = half.Texture.Height; Rlgl.DisableColorBlend();
            BeginTextureMode(half); BeginShaderMode(bright); Blit(scene, bw, bh); EndShaderMode(); EndTextureMode();
            for (int i = 0; i < 2; i++)
            {
                SetShaderValue(blur, uDir, new Vector2((1 + i * 1.6f) / bw, 0), ShaderUniformDataType.Vec2);
                BeginTextureMode(half2); BeginShaderMode(blur); Blit(half, bw, bh); EndShaderMode(); EndTextureMode();
                SetShaderValue(blur, uDir, new Vector2(0, (1 + i * 1.6f) / bh), ShaderUniformDataType.Vec2);
                BeginTextureMode(half); BeginShaderMode(blur); Blit(half2, bw, bh); EndShaderMode(); EndTextureMode();
            }
        }
        if (into is { } t) BeginTextureMode(t); else BeginDrawing();
        ClearBackground(Color.Black);
        if (fancy)
        {
            SetShaderValue(grade, uKick, kick, ShaderUniformDataType.Float); SetShaderValue(grade, uGlow, .62f, ShaderUniformDataType.Float);
            SetShaderValue(grade, uRush, rushMix, ShaderUniformDataType.Float); SetShaderValue(grade, uTime, now % 100, ShaderUniformDataType.Float);
            BeginShaderMode(grade); SetShaderValueTexture(grade, uBloom, half.Texture); Blit(scene, w, h); EndShaderMode(); Rlgl.EnableColorBlend();
        }
        BeginMode2D(view);
        if (!fancy) Scene();
        Interface(); Wipe();
        EndMode2D();
        if (left > 0) { DrawRectangle(0, 0, (int)left, h, Color.Black); DrawRectangle(w - (int)left, 0, (int)left + 1, h, Color.Black); }
        if (top > 0) { DrawRectangle(0, 0, w, (int)top, Color.Black); DrawRectangle(0, h - (int)top, w, (int)top + 1, Color.Black); }
        if (into != null) EndTextureMode(); else EndDrawing();
    }
}
