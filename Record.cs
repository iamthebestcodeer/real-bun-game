#if RECORD
using Raylib_cs;
using System.Numerics;
using static Raylib_cs.Raylib;

// Renders the tested route offscreen at 1920 x 1056, one frame per two simulation ticks,
// and writes raw RGBA frames to standard output. See bun-trailer/README.md.
partial class Game
{
    unsafe void Record()
    {
        const int width = 1920, height = 1056, total = 2807;
        SetTraceLogLevel(TraceLogLevel.None);
        SetConfigFlags(ConfigFlags.HiddenWindow);
        InitWindow(640, 352, "Bun Run recorder");
        sheet = Load("assets/sheet.png"); bg = Load("assets/grid.png");
        SetTextureWrap(bg, TextureWrap.Repeat);
        var target = LoadRenderTexture(width, height);
        scale = width / 1280f;
        byte[] inputs = File.ReadAllBytes("route.bin");
        using var output = Console.OpenStandardOutput();
        for (int frame = 0; frame < total; frame++)
        {
            for (int i = 0; i < 2; i++)
            {
                int tick = frame * 2 + i;
                if (tick < inputs.Length) Input(this, inputs[tick]);
            }
            BeginTextureMode(target);
            ClearBackground(Color.Black);
            // Framebuffers store rows bottom up; ffmpeg flips them back.
            BeginMode2D(new Camera2D { Zoom = scale });
            World();
            Hud();
            EndMode2D();
            EndTextureMode();
            var image = LoadImageFromTexture(target.Texture);
            output.Write(new ReadOnlySpan<byte>(image.Data, width * height * 4));
            UnloadImage(image);
        }
        CloseWindow();
    }
}
#endif
