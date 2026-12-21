using System.Globalization;
using System.Text;
#if BROWSER
using System.Runtime.InteropServices.JavaScript;
#endif
/// What the player has done on one course.
sealed class Record
{
    public bool Clear, Flawless;
    public float Best; // Seconds, 0 until finished.
    public int Goldens, Score;
    public byte[] Ghost = [];
}
partial class Game
{
    sealed class Settings
    {
        public float Music = .8f, Sound = .8f, Voice = 1;
        public bool Captions = true, Shake = true, Glow = true, Ghost = true, Timer = true, Assist, Fullscreen;
        public int Band, Hat;
    }
    readonly Settings set = new();
    readonly Dictionary<string, Record> records = [];
    int wallet, bands = 1, hats = 1, longest, dailyBest, dailyDay, lastLevel;
    bool saveFailed, readOnly;
    Record Rec(Level l) => Rec(l.Id);
    Record Rec(string id) { if (!records.TryGetValue(id, out var r)) records[id] = r = new(); return r; }

#if BROWSER
    [JSImport("read", "storage")] private static partial string ReadKey(string key);
    [JSImport("write", "storage")] private static partial bool WriteKey(string key, string data);
#else
    static string Folder => Environment.GetEnvironmentVariable("BUNRUN_SAVES") is { Length: > 0 } custom ? custom
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BunRun");
    static string ReadKey(string key) { string file = Path.Combine(Folder, key + ".txt"); return File.Exists(file) ? File.ReadAllText(file) : ""; }
    static bool WriteKey(string key, string data)
    {
        string file = Path.Combine(Folder, key + ".txt"); Directory.CreateDirectory(Folder);
        File.WriteAllText(file + ".tmp", data); File.Move(file + ".tmp", file, true);
        return true;
    }
#endif

    /// Ghosts are recorded inputs: one byte of keys, one byte of how many ticks they were held.
    static byte[] Squeeze(IReadOnlyList<byte> keys)
    {
        var o = new List<byte>();
        for (int i = 0; i < keys.Count;)
        {
            int n = 1; while (n < 255 && i + n < keys.Count && keys[i + n] == keys[i]) n++;
            o.Add(keys[i]); o.Add((byte)n); i += n;
        }
        return [.. o];
    }
    static byte[] Expand(byte[] runs)
    {
        var o = new List<byte>(); for (int i = 0; i + 1 < runs.Length; i += 2) for (int n = 0; n < runs[i + 1]; n++) o.Add(runs[i]);
        return [.. o];
    }

    string Encode()
    {
        var b = new StringBuilder("bunrun 2\n"); var c = CultureInfo.InvariantCulture;
        b.Append(c, $"audio {set.Music:F2} {set.Sound:F2} {set.Voice:F2}\n");
        b.Append(c, $"flags {string.Concat(new[] { set.Captions, set.Shake, set.Glow, set.Ghost, set.Timer, set.Assist, set.Fullscreen, mute }.Select(f => f ? '1' : '0'))}\n");
        b.Append(c, $"style {set.Band} {set.Hat} {bands} {hats} {wallet}\n");
        b.Append(c, $"endless {longest} {dailyDay} {dailyBest}\n");
        b.Append(c, $"last {lastLevel}\n");
        foreach (var (id, r) in records)
            if (r.Clear || r.Goldens != 0 || r.Score > 0)
                b.Append(c, $"level {id} {(r.Clear ? 1 : 0)} {(r.Flawless ? 1 : 0)} {r.Best:F3} {r.Goldens} {r.Score} {(r.Ghost.Length > 0 ? Convert.ToBase64String(r.Ghost) : "-")}\n");
        return b.ToString();
    }
    /// Damaged lines are skipped, so one bad record cannot lose the rest.
    void Decode(string data)
    {
        var lines = data.Split('\n'); if (lines[0].Trim() != "bunrun 2") return;
        foreach (string line in lines.Skip(1))
        {
            var v = line.Trim().Split(' ');
            float F(int i, float lo, float hi) => float.TryParse(v[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float f) && f >= lo && f <= hi ? f : throw new FormatException();
            int N(int i, int lo, int hi) => int.TryParse(v[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= lo && n <= hi ? n : throw new FormatException();
            try
            {
                switch (v[0])
                {
                    case "audio": (set.Music, set.Sound, set.Voice) = (F(1, 0, 1), F(2, 0, 1), F(3, 0, 1)); break;
                    case "flags": { var f = v[1].Select(ch => ch == '1').ToArray(); if (f.Length == 8) (set.Captions, set.Shake, set.Glow, set.Ghost, set.Timer, set.Assist, set.Fullscreen, mute) = (f[0], f[1], f[2], f[3], f[4], f[5], f[6], f[7]); break; }
                    case "style":
                        {
                            int band = N(1, 0, 8), hat = N(2, 0, 8), ownB = N(3, 0, 511) | 1, ownH = N(4, 0, 511) | 1, coins = N(5, 0, 9999999);
                            (bands, hats, wallet) = (ownB, ownH, coins); set.Band = (ownB >> band & 1) != 0 ? band : 0; set.Hat = (ownH >> hat & 1) != 0 ? hat : 0; break;
                        }
                    case "endless": (longest, dailyDay, dailyBest) = (N(1, 0, 999999), N(2, 0, 99999999), N(3, 0, 999999)); break;
                    case "last": lastLevel = N(1, 0, 99); break;
                    case "level":
                        {
                            var r = new Record { Clear = v[2] == "1", Flawless = v[3] == "1", Best = F(4, 0, 36000), Goldens = N(5, 0, 255), Score = N(6, 0, 99999999) };
                            if (v[7] != "-") r.Ghost = Convert.FromBase64String(v[7]);
                            records[v[1]] = r; break;
                        }
                }
            }
            catch (Exception e) when (e is FormatException or IndexOutOfRangeException) { }
        }
    }
    void LoadProgress()
    {
        if (readOnly) return;
        try
        {
            string data = ReadKey("save-v2");
            if (data != "") { Decode(data); return; }
            // First run after the original release: keep the old best score and sound choices.
            var v = ReadKey("save-v1").Split('|');
            if (v.Length < 4 || v[0] != "1") return;
            if (int.TryParse(v[1], out int best) && best is > 0 and <= 999999) Rec("original").Score = best;
            mute = v[2] == "True";
            if (v[3] == "False") set.Voice = 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); saveFailed = true; }
    }
    void SaveProgress()
    {
        if (readOnly) return;
        try { saveFailed = !WriteKey("save-v2", Encode()); }
        catch (Exception e) { Console.Error.WriteLine(e.Message); saveFailed = true; }
    }
}
