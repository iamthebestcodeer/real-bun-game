partial class Game
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }
    static void Input(Game g, byte b) => g.Step(b & 1, (b & 2) != 0, (b & 4) != 0, false);

    // Find a route using just right, jump and jump release, then replay from reset.
    bool Route(List<byte> path, ref int budget)
    {
        if (won) return true;
        if (--budget < 0) return false;
        var options = new List<(Game game, byte[] inputs)>();
        foreach (int delay in new[] { 0, 8, 16, 24, 32, 40, 48, 60, 72, 90, 108 })
            foreach (int hold in new[] { 120, 31, 12, 0 })
            {
                var g = (Game)MemberwiseClone(); g.used = (bool[])used.Clone();
                var seq = new List<byte>();
                for (int t = 0; t < delay + 220; t++)
                {
                    byte input = (byte)(1 + (t == delay ? 2 : 0) + (t >= delay && t < delay + hold ? 4 : 0));
                    Input(g, input); seq.Add(input);
                    if (g.freeze > 0) break;
                    if (g.won || (t > delay && g.grounded))
                    {
                        if (g.x > x + 115 || g.won) options.Add((g, seq.ToArray()));
                        break;
                    }
                }
            }
        foreach (var opt in options.OrderByDescending(o => o.game.x - o.game.y * .25f))
        {
            path.AddRange(opt.inputs);
            if (opt.game.Route(path, ref budget)) return true;
            path.RemoveRange(path.Count - opt.inputs.Length, opt.inputs.Length);
        }
        return false;
    }
    void Test()
    {
        Check(floors.TrueForAll(p => p.Kind is 0 or 4 || Atlas[(90 + p.Kind * 10 + p.W / 48) * 4 + 2] == p.W * 3),
            "every platform size has sharp art");
        Step(1, true, true, false); for (int i = 0; i < 53; i++) Step(1, false, true, false);
        Check(y < 170 && y > 150, "jump height");
        Reset(); Step(1, true, false, false); for (int i = 0; i < 53; i++) Step(1, false, false, false);
        Check(y > 280, "short hop");
        Reset(); paused = true; Step(1, true, true, false); Check(x == 300 && !started, "pause");
        Reset(); for (int i = 0; i < 1200 && !over; i++) Step(x < 500 ? 1 : 0, false, false, false);
        Check(over && lives == 0, "lava, respawn and game over");
        Reset(); time = .001f; for (int i = 0; i < 100; i++) Step(1, false, false, false);
        Check(over, "time out");
        Reset(); x = flags[0].X; y = flags[0].Y; Step(1, false, false, false);
        Hurt(); for (int i = 0; i < 89; i++) Step(0, false, false, false);
        Check(checkpoint == 0 && x == flags[0].X && lives == 2, "checkpoint recovery");
        Reset(); x = items[0].X; y = items[0].Y; coins = 99; Step(1, false, false, false);
        Check(coins == 0 && lives == 4, "coin rollover");
        Reset(); x = items[4].X; y = Drone(items[4]) - 12; vy = 500; Step(1, false, false, false);
        Check(used[4] && vy < 0, "drone stomp");
        Reset(); Step(0, true, false, true); Check(y > 404, "drop through console");
        Reset(); checkpoint = 1; score = 7430; lives = 2; coins = 81;
        clock = 21.5f; time = 253.5f; used[4] = muted = true; commentary = false;
        Capture();
        var restored = new Game(); restored.Course(); restored.Reset();
        restored.Decode(Encode()); restored.ContinueRun();
        Check(restored.x == flags[1].X && restored.checkpoint == 1 && restored.best == score &&
            restored.lives == lives && restored.time == time && restored.clock == clock &&
            restored.coins == coins && restored.score == score && restored.used.SequenceEqual(used) &&
            restored.muted && !restored.commentary && !restored.started, "checkpoint and settings round trip");
        restored.Decode("1|7430|True|False|99|0|0|1|NaN|1|0");
        Check(restored.saved == null && restored.best == 7430, "invalid checkpoint discarded");
        Reset(); int budget = 800; List<byte> path = [];
        Check(Route(path, ref budget), "found continuous route");
        Reset(); int before = 0;
        foreach (byte b in path)
        {
            if ((b & 2) != 0) before++;
            Input(this, b);
        }
        Check(won && checkpoint == 2 && lives >= 3 && score > 1730, "finish without damage");
        Check(before == 36 && path.Count == 5320 && score == 11030, "original timing and score");
        Console.WriteLine($"{before} jumps, {path.Count / 120f:F2}s, {score} points");
        if (!File.Exists("route.bin") || !path.SequenceEqual(File.ReadAllBytes("route.bin")))
            File.WriteAllBytes("route.bin", path.ToArray());
    }
}
