#if BROWSER
using System.Runtime.InteropServices.JavaScript;
#endif
partial class Game
{
    // Checkpoints are snapshots. Taking a different route after resuming cannot duplicate pickups.
    record Snapshot(int Flag, int Points, int Coins, int Lives, float Time, float Clock, string Pickups);
    Snapshot saved;
    int best;
    bool saveFailed;
#if BROWSER
    [JSImport("read", "storage")] private static partial string ReadSave();
    [JSImport("write", "storage")] private static partial bool WriteSave(string data);
#else
    static string SavePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BunRun", "save-v1.txt");
    static string ReadSave() => File.Exists(SavePath) ? File.ReadAllText(SavePath) : "";
    static bool WriteSave(string data)
    {
        string file = SavePath;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file + ".tmp", data);
        File.Move(file + ".tmp", file, true);
        return true;
    }
#endif
    string Encode()
    {
        string header = $"1|{best}|{muted}|{commentary}";
        return saved is { } s ? header + $"|{s.Flag}|{s.Points}|{s.Coins}|{s.Lives}|{s.Time:R}|{s.Clock:R}|{s.Pickups}" : header;
    }

    void Decode(string data)
    {
        var v = data.Split('|');
        if (v.Length is not (4 or 11) || v[0] != "1" ||
            !int.TryParse(v[1], out int high) || high is < 0 or > 999999 ||
            !bool.TryParse(v[2], out bool quiet) || !bool.TryParse(v[3], out bool talk)) return;
        best = high; muted = quiet; commentary = talk;
        saved = null;
        if (v.Length == 11 && int.TryParse(v[4], out int flag) && flag >= 0 && flag < flags.Count &&
            int.TryParse(v[5], out int points) && points >= 0 && points <= best &&
            int.TryParse(v[6], out int count) && count is >= 0 and < 100 &&
            int.TryParse(v[7], out int health) && health is > 0 and <= 99 &&
            float.TryParse(v[8], out float left) && left is > 0 and <= 275 &&
            float.TryParse(v[9], out float phase) && phase is >= 0 and <= 300 &&
            v[10].Length == used.Length && v[10].All(c => c is '0' or '1'))
            saved = new(flag, points, count, health, left, phase, v[10]);
    }

    void LoadProgress()
    {
        try { Decode(ReadSave()); }
        catch (Exception e) { Console.Error.WriteLine(e.Message); saveFailed = true; }
    }

    void Capture()
    {
        best = Math.Max(best, score);
        saved = new(checkpoint, score, coins, lives, time, clock,
            new string(used.Select(taken => taken ? '1' : '0').ToArray()));
    }

    void ContinueRun()
    {
        if (saved is not { } s) return;
        Reset();
        checkpoint = s.Flag; score = s.Points; coins = s.Coins; lives = s.Lives;
        time = s.Time; clock = s.Clock;
        for (int i = 0; i < used.Length; i++) used[i] = s.Pickups[i] == '1';
        Spawn();
        // Wait for movement before restarting the timer.
    }

    void StoreProgress(bool settingsChanged, int previousFlag)
    {
        bool newBest = started && score > best;
        bool reached = checkpoint > previousFlag;
        bool clear = (won || over) && checkpoint >= 0 && saved != null;
        if (!settingsChanged && !newBest && !reached && !clear) return;
        if (newBest) best = score;
        if (reached) Capture();
        if (clear) saved = null;
        try { saveFailed = !WriteSave(Encode()); }
        catch (Exception e) { Console.Error.WriteLine(e.Message); saveFailed = true; }
    }
}
