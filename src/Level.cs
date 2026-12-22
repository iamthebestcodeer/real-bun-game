using static System.MathF;

enum PlatKind : byte { Static, MoveH, MoveV, Crumble }
/// Style 0 and 4 are walk-through masonry from the original course; everything else can be dropped through.
record struct Plat(float X, float Y, float W, int Style, PlatKind Kind = PlatKind.Static, float Phase = 0);
enum ItemKind : byte { Coin, Star, Box = 3, Golden, Orb }
record struct Item(float X, float Y, ItemKind Kind);
enum FoeKind : byte { Drone, Walker, Spiker, Cannon }
/// Every enemy moves as a pure function of the clock, so a run is deterministic and cheap to clone.
record struct Foe(float X, float Y, FoeKind Kind, float Min = 0, float Max = 0);
record struct Laser(float X, float Top, float Bottom);
record struct Sign(float X, float Y, string Text);
/// What a map of the daily run does differently. Ordinary levels never set one.
enum Quirk : byte { None, Hot, Moon, Bugs, Tree, Dark, Retry }
enum T : byte { Air, Solid, Crate, Spike, BeltR, BeltL }

/// Immutable description of a course. Everything that changes during play lives in Sim.
sealed class Level
{
    public const int Cell = 48;
    public string Id = "", Name = "", Music = "start";
    public int World, W, H, Index;
    public T[] Tiles = [];
    public short[] CrateId = [];
    public int[] Base = [];            // Lowest visible pixel per column; lava sits just above it.
    public readonly List<Plat> Plats = [];
    public readonly List<Item> Items = [];
    public readonly List<Foe> Foes = [];
    public readonly List<int> Vents = [];
    public readonly List<(float X, float Y)> Fans = [], Springs = [], Flags = [];
    public readonly List<Laser> Lasers = [];
    public readonly List<Sign> Signs = [];
    public readonly List<int> Seams = [];
    public (float X, float Y) Start;
    public float Finish, FinishY, Ceiling = -4000;
    public float ChaseFrom = float.MaxValue, ChaseTo = float.MaxValue, ChaseSpeed = 430;
    public int Boss, Crates, Goldens;
    public float ArenaL, ArenaR, BossX, FloorY;
    public bool Classic, Endless, Daily;
    public Quirk Quirk; public string Rule = "";
    /// Gold medal time in seconds. Measured from the test bot's route with a human margin.
    public float Par;
    static readonly Dictionary<string, string[]> chunks = [];
    public static readonly List<Level> All = [];
    static readonly List<string> endless = [];
    /// The maps of the daily run, in the order they take turns. Parts go from easy to hard.
    public record DailyMap(string Name, int World, string Music, Quirk Quirk, string Rule) { public string[] Parts = []; }
    public static readonly List<DailyMap> Maps = [];

    public T At(int c, int r) => c < 0 ? T.Solid : c >= W || r < 0 || r >= H ? T.Air : Tiles[r * W + c];
    public float Lava(float x) => Base.Length == 0 ? 669 : Base[Math.Clamp((int)(x / Cell), 0, W - 1)] - 51;
    public float Bottom(float x) => Base.Length == 0 ? 720 : Base[Math.Clamp((int)(x / Cell), 0, W - 1)];

    public static void LoadAll(string text)
    {
        All.Clear(); chunks.Clear(); endless.Clear(); Maps.Clear();
        List<string> rows = null; Level level = null;
        List<(Level L, string[] Parts, List<string> Signs)> plans = [];
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd();
            if (line.StartsWith("//")) continue;
            if (line.StartsWith("@chunk "))
            {
                var v = line[7..].Split(' ');
                rows = []; chunks[v[0]] = null; string key = v[0]; pending = (key, rows);
                if (v.Length > 1 && v[1] == "endless") endless.Add(key);
            }
            else if (line.StartsWith("@level "))
            {
                Flush(); rows = null;
                var v = line[7..].Split('|', StringSplitOptions.TrimEntries);
                level = new Level { Id = v[0], Name = v[1], World = int.Parse(v[2]), Music = v[3], Par = float.Parse(v[4]) };
                if (v.Length > 5) level.ChaseSpeed = float.Parse(v[5]);
            }
            else if (line.StartsWith("@daily "))
            {
                Flush(); rows = null; level = null;
                var v = line[7..].Split('|', StringSplitOptions.TrimEntries); Maps.Add(new(v[0], int.Parse(v[1]), v[2], Enum.Parse<Quirk>(v[3]), v[4]));
            }
            else if (line.StartsWith("+ ") && level == null && Maps.Count > 0) Maps[^1].Parts = line[2..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            else if (line.StartsWith("+ ") && level != null) plans.Add((level, line[2..].Split(' ', StringSplitOptions.RemoveEmptyEntries), []));
            else if (line.StartsWith("! ")) plans[^1].Signs.Add(line[2..]);
            else if (rows != null && line.Length > 0) { rows.Add(line); Flush(); }
        }
        foreach (var (l, parts, signs) in plans) { l.Build(parts, signs); l.Index = All.Count; All.Add(l); }
        var classic = Original(); classic.Index = All.Count; All.Add(classic);
        void Flush() { if (pending.Key != null) chunks[pending.Key] = pending.Rows.ToArray(); }
    }
    static (string Key, List<string> Rows) pending;

    /// Chunks begin and end on solid ground, so any sequence joins up. A ^n suffix raises a chunk by n tiles.
    void Build(string[] parts, List<string> signs)
    {
        var plan = parts.Select(p => p.Split('^')).Select(p => (Rows: chunks[p[0]], Lift: p.Length > 1 ? int.Parse(p[1]) : 0)).ToList();
        H = plan.Max(p => p.Rows.Length + p.Lift);
        H = Math.Max(H, 15);
        W = plan.Sum(p => p.Rows.Max(r => r.Length));
        Tiles = new T[W * H]; CrateId = new short[W * H]; Base = new int[W];
        int left = 0;
        foreach (var (rows, lift) in plan)
        {
            int width = rows.Max(r => r.Length), top = H - lift - rows.Length;
            Seams.Add(left);
            for (int c = 0; c < width; c++)
            {
                Base[left + c] = (H - lift) * Cell;
                if (rows[^1].Length > c && rows[^1][c] is '#' or '>' or '<')
                    for (int r = H - lift; r < H; r++) Tiles[r * W + left + c] = T.Solid;
            }
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++) Put(rows[r], c, left + c, top + r, signs);
            left += width;
        }
        for (int i = 0; i < Tiles.Length; i++) if (Tiles[i] == T.Crate) CrateId[i] = (short)Crates++;
        // Patrols and beams depend on the finished terrain.
        for (int i = 0; i < Foes.Count; i++)
        {
            var f = Foes[i];
            int r = (int)(f.Y / Cell), c = (int)(f.X / Cell), a = c, b = c;
            if (f.Kind is FoeKind.Walker or FoeKind.Spiker)
            {
                bool Walk(int k) => At(k, r) == T.Air && (At(k, r + 1) is not (T.Air or T.Spike) || Plats.Exists(p => p.Kind == PlatKind.Static && p.Y == (r + 1) * Cell && k * Cell >= p.X && k * Cell < p.X + p.W));
                while (a > c - 6 && Walk(a - 1)) a--;
                while (b < c + 6 && Walk(b + 1)) b++;
                Foes[i] = f with { Min = a * Cell + 26, Max = b * Cell + 22 };
            }
            if (f.Kind == FoeKind.Cannon)
            {
                while (a > c - 17 && At(a - 1, r) == T.Air) a--;
                Foes[i] = f with { Min = a * Cell + 10 };
            }
        }
        for (int i = 0; i < Lasers.Count; i++)
        {
            int c = (int)(Lasers[i].X / Cell), r = (int)(Lasers[i].Top / Cell);
            while (r < H - 1 && At(c, r + 1) is T.Air or T.Spike) r++;
            Lasers[i] = Lasers[i] with { Bottom = (r + 1) * Cell };
        }
        Goldens = Items.Count(i => i.Kind == ItemKind.Golden);
    }

    void Put(string row, int k, int c, int r, List<string> signs)
    {
        char ch = row[k];
        float x = c * Cell + 24, y = r * Cell + 24, foot = (r + 1) * Cell;
        bool first = k == 0 || row[k - 1] != ch;
        int Run() { int n = 1; while (k + n < row.Length && row[k + n] == ch) n++; return n; }
        switch (ch)
        {
            case '#': Tiles[r * W + c] = T.Solid; break;
            case 'x': Tiles[r * W + c] = T.Crate; break;
            case '^': Tiles[r * W + c] = T.Spike; break;
            case '>': Tiles[r * W + c] = T.BeltR; break;
            case '<': Tiles[r * W + c] = T.BeltL; break;
            case '=': if (first) Plats.Add(new(c * Cell, r * Cell, Run() * Cell, 5)); break;
            case '-': if (first) for (int i = 0, n = Run(); i < n; i += 2) Plats.Add(new((c + i) * Cell, r * Cell, Math.Min(2, n - i) * Cell, 6, PlatKind.Crumble)); break;
            case 'm': Plats.Add(new(c * Cell, r * Cell, 144, 7, PlatKind.MoveH, c * .37f)); break;
            case 'n': Plats.Add(new(c * Cell, r * Cell, 144, 7, PlatKind.MoveV, c * .37f)); break;
            case 'o': Items.Add(new(x, y, ItemKind.Coin)); break;
            case '*': Items.Add(new(x, y, ItemKind.Star)); break;
            case 'G': Items.Add(new(x, y, ItemKind.Golden)); break;
            case 'D': Items.Add(new(x, y, ItemKind.Orb)); break;
            case 'd': Foes.Add(new(x, y, FoeKind.Drone)); break;
            case 'w': Foes.Add(new(x, y, FoeKind.Walker)); break;
            case 'W': Foes.Add(new(x, y, FoeKind.Spiker)); break;
            case 'k': Foes.Add(new(x, y, FoeKind.Cannon)); break;
            case 'T': Springs.Add((x, foot)); break;
            case 'u': Fans.Add((x, foot)); break;
            case 'j': Vents.Add((int)x); break;
            case 'l': Lasers.Add(new(x, r * Cell, 0)); break;
            case 'F': Flags.Add((x, foot)); break;
            case 'P': if (Start == default) Start = (x, foot); break;
            case 'E': Finish = x; FinishY = foot; break;
            case 'C': ChaseFrom = x; break;
            case 'c': ChaseTo = x; break;
            case '[': ArenaL = c * Cell; break;
            case ']': ArenaR = (c + 1) * Cell; break;
            case 'B': Boss = 1; BossX = x; FloorY = foot; break;
            case 'S': Boss = 2; BossX = x; FloorY = foot; break;
            case >= '1' and <= '9': if (ch - '1' < signs.Count) Signs.Add(new(x, foot, signs[ch - '1'])); break;
        }
    }

    /// An endless course is a seeded shuffle of the same tested chunks, getting harder as it goes.
    public static Level Shuffle(int seed)
    {
        var rand = new Random(seed); var parts = new List<string> { "go" };
        string last = "";
        for (int i = 0; i < 70; i++)
        {
            int reach = Math.Min(endless.Count, 7 + i * 2);
            string pick; do pick = endless[rand.Next(Math.Max(0, reach - 14), reach)]; while (pick == last);
            parts.Add(last = pick);
        }
        return Chain(parts, new Level { Id = "endless", Name = "ENDLESS", World = 1, Music = "rush" });
    }
    static Level Chain(List<string> parts, Level l)
    {
        parts.Add("end"); l.Endless = true; l.ChaseSpeed = 330;
        l.Build([.. parts], []);
        l.Flags.Clear(); l.Goldens = 0; l.Boss = 0;
        l.ChaseFrom = l.Start.X + 200; l.ChaseTo = l.Finish - 1200;
        return l;
    }
    static int DayNumber(int day) => new DateOnly(day / 10000, day / 100 % 100, day % 100).DayNumber;
    public static DailyMap MapOf(int day) => Maps[DayNumber(day) % Maps.Count];
    /// The map whose turn it is, its parts dealt in an order that belongs to the date. Every part turns up before any comes back.
    public static Level Today(int day, int length = 70)
    {
        var map = MapOf(day); var rand = new Random(day); var parts = new List<string> { "go" }; string last = "";
        for (int round = 0; parts.Count < length; round++)
        {
            // The first time round the easier half comes first.
            int half = map.Parts.Length / 2; var a = map.Parts[..half]; var b = map.Parts[half..];
            if (round > 0) (a, b) = ([.. a, .. b], []);
            rand.Shuffle(a); rand.Shuffle(b); if (a[0] == last) (a[0], a[^1]) = (a[^1], a[0]);
            parts.AddRange(a); parts.AddRange(b); last = parts[^1];
        }
        return Chain(parts, new Level { Id = "daily", Name = map.Name, World = map.World, Music = map.Music, Quirk = map.Quirk, Rule = map.Rule, Daily = true });
    }
    public static IReadOnlyList<string> EndlessChunks => endless;
    public static Level Single(string chunk)
    {
        var map = Maps.Find(m => m.Parts.Contains(chunk) && !endless.Contains(chunk));
        var l = new Level { Id = chunk, World = map?.World ?? 1, Quirk = map?.Quirk ?? Quirk.None }; l.Build(["go", chunk, "end"], []); return l;
    }

    /// The course from the first release, unchanged. The regression replay runs on it.
    static Level Original()
    {
        var l = new Level { Id = "original", Name = "THE ORIGINAL", World = 1, Classic = true, Finish = 532 * 48, FinishY = 526, Ceiling = 156, Start = (300, 404), Par = 46 };
        void P(int x, int y, int w, int kind = 0) => l.Plats.Add(new(x * 48, y, w * 48, kind));
        void I(float x, int y, int k = 0)
        {
            if (k == 2) l.Foes.Add(new(x * 48, y, FoeKind.Drone)); else l.Items.Add(new(x * 48, y, (ItemKind)k));
        }
        void Line(int x, int y, int n, int step = 2) { for (int i = 0; i < n; i++) I(x + i * step, y); }
        void Pit(int x) => l.Vents.Add(x * 48);
        void Flag(int x, int y) { l.Flags.Add((48 * x, y)); P(x - 2, y, 8); }
        P(-12, 478, 22); P(5, 404, 5, 1); P(13, 623, 24); Pit(11);
        I(15, 215); I(15, 312); I(15, 597); I(20, 166);
        P(20, 404, 7, 1); P(23, 196, 4, 3); I(29, 218, 2);
        P(31, 338, 8, 2); P(37, 574, 23); P(34, 362, 22, 4);
        for (int i = 18; i < 37; i += 3) I(i, 597, 3);
        I(40, 272, 1); P(39, 312, 2, 4); P(49, 312, 2, 4);
        for (int i = 39; i < 59; i += 3) P(i, 164, 3, 3);
        I(43, 529, 3); I(48, 527, 1); P(54, 338, 8, 2); P(59, 526, 5);
        P(62, 362, 6, 4); P(66, 312, 4, 4); P(67, 623, 5); Pit(65);
        P(72, 436, 4, 3); I(74, 380, 3); P(76, 568, 4); Pit(81);
        P(78, 312, 4, 2); P(82, 360, 5, 2); P(84, 622, 7); Line(84, 580, 3);
        I(86, 300); I(86, 226); I(86, 150, 1); P(89, 196, 3, 3);
        P(92, 476, 4); P(94, 310, 6, 2); P(100, 358, 3, 2); P(103, 406, 4, 2);
        P(97, 574, 13); I(104, 548, 3); P(107, 502, 4, 3); Pit(112);
        Flag(117, 526);
        for (int j = 0; j < 3; j++)
        {
            int x = 123 + j * 45;
            P(x + 5, 450 - j * 26, 5 - j, 1); P(x + 15, 338 + j * 38, 5, 2);
            P(x + 25, 250 + j * 32, 4, 3);
            if (j == 1) { P(x + 31, 196, 3, 3); Line(x + 31, 154, 2); }
            if (j == 2) { P(x + 8, 232, 5, 2); I(x + 10, 184, 1); }
            P(x + 13, 610, 10); P(x + 28, 562, 6); P(x + 35, 402, 5, 2); P(x + 40, 526, 5);
            Line(x + 5, 380, 3); Line(x + 15, 278, 3); I(x + 27, 178 + j * 32, 1);
            Line(x + 16, 568, 3); I(x + 31, 536, 3); I(x + 21, 363, 2);
            Pit(x + 11); Pit(x + 25); Pit(x + 37);
            if (j > 0) I(x + 39, 292, 2);
        }
        Flag(260, 526);
        for (int j = 0; j < 3; j++)
        {
            int x = 266 + j * 45;
            P(x + 5, 394 + j * 34, 4, 3); P(x + 14, 254 + j * 46, 4, 3); P(x + 24, 318 - j * 48, 4, 1);
            if (j == 1) { P(x + 19, 426, 3, 2); Line(x + 18, 374, 3); }
            if (j == 2) { P(x + 37, 252, 3, 3); I(x + 38, 195, 1); }
            P(x + 34, 414, 4, 2); P(x + 41, 526, 4);
            P(x + 12, 596, 5); P(x + 23, 550, 4); P(x + 32, 614, 4);
            I(x + 7, 322); I(x + 11, 205); I(x + 16, 184 + j * 46, 1); Line(x + 24, 250 - j * 48, 2);
            I(x + 29, 361, 2); I(x + 18, 478, 2); I(x + 34, 585, 3);
            Pit(x + 2); Pit(x + 20); Pit(x + 30); Pit(x + 39);
        }
        Flag(403, 526);
        for (int j = 0; j < 2; j++)
        {
            int x = 409 + j * 54;
            P(x + 6, 406, 4, 1); P(x + 15, 276, 4, 3); P(x + 25, 396, 3, 2);
            P(x + 35, 510 - j * 78, 4); P(x + 44, 368 - j * 94, 4, 3); P(x + 51, 526, 3);
            P(x + 14, 582, 4); P(x + 26, 620, 3);
            Line(x + 6, 343, 2); I(x + 16, 210, 1); I(x + 20, 165);
            I(x + 30, 321, 2); I(x + 40, 330, 2); Line(x + 44, 300 - j * 94, 2);
            Pit(x + 3); Pit(x + 12); Pit(x + 22); Pit(x + 32); Pit(x + 42); Pit(x + 49);
        }
        P(517, 526, 32); Line(519, 454, 6);
        return l;
    }
}
