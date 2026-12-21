using Raylib_cs;
using static Raylib_cs.Raylib;

partial class Game
{
    enum Line { Start, Coins, Nice, Bounce, Up, Whoa, Watch, Clean, Love, Flag }
    readonly string[] clips = ["start", "coins", "nice", "bounce", "up", "whoa", "watch", "clean", "love", "flag"];
    readonly Sound[] voice = new Sound[10];
    readonly float[] available = new float[10];
    bool commentary = true, reportLines;
    int speaking = -1;
    float duck, nextLine, voiceHint;
    Line? pending;

    void LoadCommentary()
    {
        for (int i = 0; i < clips.Length; i++)
            voice[i] = LoadSound($"assets/voice/{clips[i]}.wav");
    }

    void Silence()
    {
        if (speaking >= 0) StopSound(voice[speaking]);
        speaking = -1;
        pending = null;
    }

    void Say(Line line)
    {
        if (!audio || muted || !commentary) return;
        int id = (int)line;
        bool important = line == Line.Flag || won;
        if (clock < available[id] && !important) return;
        if (speaking >= 0)
        {
            if (important) pending = line;
            return;
        }
        if (!important && clock < nextLine) return;
        speaking = id;
        available[id] = clock + (line switch
        {
            Line.Start => float.PositiveInfinity,
            Line.Clean => 18,
            Line.Coins or Line.Bounce or Line.Watch => 10,
            _ => 6.5f
        });
        nextLine = clock + voice[id].FrameCount / 44100f + (clock < 10 ? .28f : .68f);
        PlaySound(voice[id]);
        if (reportLines) Console.WriteLine($"Commentary {clock:F2}s {clips[id]}");
    }

    void UpdateCommentary(float dt)
    {
        voiceHint -= dt;
        if (speaking >= 0 && !IsSoundPlaying(voice[speaking]))
        {
            speaking = -1;
            if (pending is Line line) { pending = null; Say(line); }
        }
        if (started && !paused && !won && !over && freeze <= 0 && vx > 0 && clock >= nextLine)
        {
            // Leave room for the flag call while still allowing a short reaction on approach.
            if (checkpoint + 1 >= flags.Count || flags[checkpoint + 1].X - x > 600)
            {
                if (x > 92 * 48 && x < 100 * 48) Say(Line.Clean);
                if (x > 49 * 48 && x < 56 * 48) Say(Line.Bounce);
                foreach (var v in vents)
                    if (v - x is > 360 and < 630 && Jet(v) > 0 && y > 380) Say(Line.Watch);
                for (int i = 0; i < items.Count; i++)
                {
                    if (used[i]) continue;
                    var item = items[i];
                    float ahead = item.X - x;
                    if (item.Kind == 2 && ahead is > 320 and < 640 && MathF.Abs(Drone(item) - y) < 200)
                        Say(Line.Watch);
                    if (item.Kind == 0 && ahead is > 100 and < 560) Say(Line.Coins);
                }
                foreach (var platform in floors)
                    if (platform.Kind == 1 && platform.X - x is > 140 and < 520 && x > 100 * 48)
                        Say(Line.Bounce);
            }
            // A jump may start during the previous call. Catch it while Bun is still rising.
            if (vy < -350) Say(Line.Up);
            if (vy > 940 && y > 485) Say(Line.Whoa);
        }
        duck = Math.Clamp(duck + dt * (speaking >= 0 ? 18 : -3), 0, 1);
    }
}
