#if RECORD
using Raylib_cs;
using static Raylib_cs.Raylib;
/// Renders exact moments off screen for checking art and making store pictures. PLACE[@SECONDS][:WxH]=FILE
partial class Game
{
    void Shots(string[] jobs)
    {
        SetTraceLogLevel(TraceLogLevel.Warning); SetConfigFlags(ConfigFlags.HiddenWindow); InitWindow(1280, 704, "Bun Run"); LoadArt();
        foreach (string job in jobs)
        {
            var side = job.Split('='); var size = side[0].Split(':'); var at = size[0].Split('@'); int w = 1280, h = 704; if (size.Length > 1) { var v = size[1].Split('x'); w = int.Parse(v[0]); h = int.Parse(v[1]); }
            float t = at.Length > 1 ? float.Parse(at[1]) : 1.2f; touch = false; everything = true;
            var target = LoadRenderTexture(w, h); if (sim == null) ToTitle(); Render(target); // Sizes the view first.
            string place = at[0]; iris = 0; closing = false; set.Hat = 0; set.Band = 0;
            if (place.StartsWith("touch+")) { touch = true; place = place[6..]; }
            if (place.Contains('+')) { var v = place.Split('+'); place = v[0]; set.Hat = int.Parse(v[1]); set.Band = int.Parse(v[2]); }
            script = null;
            switch (place)
            {
                case "title": demoAt = 0; ToTitle(); break;
                case "wardrobe": wallet = 420; hats = 0b1011; bands = 0b10111; Go(Screen.Wardrobe); break;
                case "settings": ToTitle(); overlayFrom = Screen.Title; Go(Screen.Settings); break;
                case "credits": ToTitle(); Go(Screen.Credits); break;
                case ['m', 'a', 'p', ..]: mapAt = int.Parse(place[3..]); if (mapAt < 13) { var r = Rec(Level.All[mapAt]); r.Clear = true; r.Best = Level.All[mapAt].Par - 2; r.Goldens = 5; r.Score = 48210; } KeepLayers(MapWorld); Go(Screen.Levels); break;
                case ['e', 'n', 'd', ..]: Endless(false); if (place.Length > 7) { sim.x = float.Parse(place[7..]) * 48; sim.y = 60; sim.started = sim.assist = true; MoveCamera(0, true); script = [.. Enumerable.Repeat((byte)1, 9000)]; scriptAt = 0; } break;
                case ['p', 'a', 'r', 't', '_', ..]: { var l = Level.Single(place[5..]); Begin(l); Go(Screen.Play); cardT = 0; script = new Bot(l).Solve(); scriptAt = 0; break; } // One section of a course.
                case ['d', 'a', 'y', ..]: daily = true; Begin(Level.Today(int.Parse(place[3..]))); Go(Screen.Play); script = [.. Enumerable.Repeat((byte)0, 9000)]; scriptAt = 0; break;
                default: Start(Level.All.Find(l => l.Id == place.TrimEnd('p', 'r'))); script = Route(place.TrimEnd('p', 'r')); scriptAt = 0; break;
            }
            iris = 0; float clock = 0; for (; clock < t; clock += 1 / 60f) { menuT += 1 / 60f; if (screen == Screen.Results) resultT += 1 / 60f; if (hype) sim.hype = 100; if (boost && clock > t - 1.2f && sim.rush <= 0) { sim.hype = 100; sim.Step(new() { Dir = 1, Rush = true }); } Advance(1 / 60f); }
            if (place.EndsWith('p')) Go(Screen.Pause);
            iris = 0; Render(target); var image = LoadImageFromTexture(target.Texture); ImageFlipVertical(ref image); ImageFormat(ref image, PixelFormat.UncompressedR8G8B8); ExportImage(image, side[1]); UnloadImage(image); UnloadRenderTexture(target);
            Console.WriteLine($"{side[0]} x {sim.x / 48:F1} y {sim.y / 48:F1} combo {sim.combo} deaths {sim.deaths} won {sim.won} fps {MeasureFrames(w, h):F2}ms");
        }
        CloseWindow();
    }
    // Saves the final mix while playing, at real speed even on a silent device. Set AUDIOTAP to a file name.
    static FileStream tap; static readonly System.Diagnostics.Stopwatch tapClock = new(); static long tapped;
    static unsafe void TapAudio()
    {
        if (Environment.GetEnvironmentVariable("AUDIOTAP") is not { Length: > 0 } file) return;
        tap = File.Create(file); tapClock.Start(); AttachAudioMixedProcessor(&Tap);
    }
    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    static unsafe void Tap(void* data, uint frames)
    {
        if (tapped < 44100L * 90) tap.Write(new ReadOnlySpan<byte>(data, (int)frames * 8));
        tapped += frames; double ahead = tapped / 44100.0 - tapClock.Elapsed.TotalSeconds; if (ahead > .02) Thread.Sleep((int)(ahead * 1000));
    }

    const string GL = "libGL.so.1";
    [System.Runtime.InteropServices.DllImport(GL)] static extern unsafe void glGenQueries(int n, uint* ids);
    [System.Runtime.InteropServices.DllImport(GL)] static extern void glBeginQuery(uint target, uint id);
    [System.Runtime.InteropServices.DllImport(GL)] static extern void glEndQuery(uint target);
    [System.Runtime.InteropServices.DllImport(GL)] static extern unsafe void glGetQueryObjectui64v(uint id, uint name, ulong* value);
    /// Plays tested runs as fast as they draw. Reports the processor time to update and draw a frame, the graphics time and the garbage made.
    unsafe void Bench(string[] ids)
    {
        SetTraceLogLevel(TraceLogLevel.None); SetConfigFlags(ConfigFlags.HiddenWindow); InitWindow(1280, 704, "Bun Run"); LoadArt(); everything = true; var target = LoadRenderTexture(1920, 1056); uint query; glGenQueries(1, &query);
        List<double> all = [], allGpu = []; ToTitle(); for (int i = 0; i < 90; i++) { Advance(1 / 60f); Render(target); }
        foreach (string id in ids)
        {
            Start(Level.All.Find(l => l.Id == id)); script = Route(id); scriptAt = 0; List<double> step = [], draw = [], gpu = []; long garbage = 0;
            for (float after = 0; after < 1.5f;)
            {
                long g0 = GC.GetAllocatedBytesForCurrentThread(), t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                Advance(1 / 60f); menuT += 1 / 60f; if (screen == Screen.Results) { resultT += 1 / 60f; after += 1 / 60f; }
                long t1 = System.Diagnostics.Stopwatch.GetTimestamp(); glBeginQuery(0x88BF, query); Render(target); Rlgl.DrawRenderBatchActive(); long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
                garbage += GC.GetAllocatedBytesForCurrentThread() - g0; glEndQuery(0x88BF); ulong ns; glGetQueryObjectui64v(query, 0x8866, &ns);
                step.Add((t1 - t0) / 1e3); draw.Add((t2 - t1) / 1e3); gpu.Add(ns / 1e3);
            }
            all.AddRange(draw); allGpu.AddRange(gpu); Console.WriteLine($"{id,-9} step {Mid(step),6:F1} us  draw {Mid(draw),6:F0} us (99%: {Mid(draw, .99),6:F0})  gpu {Mid(gpu, .1),6:F0} at best, {Mid(gpu),6:F0} us (99%: {Mid(gpu, .99),6:F0})  {garbage / step.Count,6} bytes a frame");
        }
        Console.WriteLine($"ALL draw {Mid(all):F0} us, gpu {Mid(allGpu, .1):F0} at best, {Mid(allGpu):F0} us, collections {GC.CollectionCount(0)}, memory {Environment.WorkingSet / 1048576} MB"); CloseWindow();
        static double Mid(List<double> v, double at = .5) => v.Order().ElementAt((int)((v.Count - 1) * at));
    }

    /// Writes a tested run as raw 1920 x 1056 RGBA frames at 60 a second, bottom row first. See tools/record.sh.
    unsafe void Film(string id)
    {
        SetTraceLogLevel(TraceLogLevel.None); SetConfigFlags(ConfigFlags.HiddenWindow); InitWindow(1280, 704, "Bun Run"); LoadArt(); everything = true;
        var target = LoadRenderTexture(1920, 1056); ToTitle(); Render(target); Start(Level.All.Find(l => l.Id == id)); script = Route(id); scriptAt = 0;
        using var output = Console.OpenStandardOutput(); int f = 0;
        for (float after = 0; after < 3.5f; f++)
        {
            Advance(1 / 60f); menuT += 1 / 60f; if (screen == Screen.Results) { resultT += 1 / 60f; after += 1 / 60f; }
            Render(target); var image = LoadImageFromTexture(target.Texture); output.Write(new ReadOnlySpan<byte>(image.Data, 1920 * 1056 * 4)); UnloadImage(image);
            if (Environment.GetEnvironmentVariable("TRACE") == "1") Console.Error.WriteLine($"{f} {Px:F2} {Py:F2} {camX:F2} {camY:F2} {sim.dead:F2} {hold:F2}");
        }
        CloseWindow();
    }
    bool hype = Environment.GetEnvironmentVariable("HYPE") == "1", boost = Environment.GetEnvironmentVariable("HYPE") == "2";
    float MeasureFrames(int w, int h)
    {
        var t = LoadRenderTexture(w, h); var watch = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 20; i++) Render(t);
        var image = LoadImageFromTexture(t.Texture); UnloadImage(image); float ms = (float)watch.Elapsed.TotalMilliseconds / 21; UnloadRenderTexture(t); return ms;
    }
}
#endif
