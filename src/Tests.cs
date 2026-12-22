partial class Game
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("FAIL " + name);
        Console.WriteLine("PASS " + name);
    }
    static Sim Play(Level l, IEnumerable<byte> keys) { var s = new Sim(l); foreach (byte b in keys) s.Step(In.Unpack(b)); return s; }
    static Sim Hold(Sim s, In input, int ticks) { for (int i = 0; i < ticks; i++) { s.Step(input); input.Jump = input.Dash = input.Rush = false; } return s; }

    /// Runs without a window. Every course, boss and golden bun is replayed with real inputs.
    static void Test()
    {
        var old = Level.All[^1];
        // The first release's movement, course and timing must never change.
        var keys = Route("original"); var classic = Play(old, keys);
        Check(classic.won && classic.tick == 5320 && classic.deaths == 0 && classic.checkpoint == 2 && keys.Count(k => (k & 2) != 0) == 36, "original course: 36 jumps in 5320 ticks");
        Check(Hold(new Sim(old), new() { Dir = 1, Jump = true, Hold = true }, 54).y is > 150 and < 170, "full jump height");
        Check(Hold(new Sim(old), new() { Dir = 1, Jump = true }, 54).y > 280, "short hop");
        Check(Hold(new Sim(old), new() { Jump = true, Down = true }, 60).y > 404, "drop through a platform");
        Check(old.Plats.TrueForAll(p => p.Style is 0 or 4 || Classic.Rects[(90 + p.Style * 10 + (int)p.W / 48) * 4 + 2] == p.W * 3), "every original platform has sharp art");

        Check(Level.All.Count == 13, "thirteen courses load");
        foreach (var l in Level.All)
        {
            var s = Play(l, Route(l.Id));
            Check(s.won && s.deaths == 0 && s.time <= l.Par && (l.Boss == 0 || s.bossHp == 0), $"{l.Id} {l.Name}: finished unhurt in {s.time:F1}s, target {l.Par:0}s");
        }
        var buns = File.ReadAllLines("assets/routes/goldens.txt").Select(line => line.Split(' ')).ToList();
        foreach (var l in Level.All.Where(l => l.Goldens > 0))
        {
            int got = 0; foreach (var b in buns.Where(b => b[0] == l.Id)) got |= Play(l, Expand(Convert.FromBase64String(b[1]))).goldens;
            Check(l.Goldens == 3 && got == 7, $"{l.Id}: all three golden buns can be reached");
        }

        Check(Level.All.Where(l => l.World == 4).All(l => l.Lasers.Count > 0 && l.Lasers.TrueForAll(z => z.Bottom - z.Top >= 90)), "every laser in production reaches across the path");

        // New moves, on a flat stretch.
        Sim Flat() { var s = new Sim(Level.Single("go")); return Hold(s, new() { Dir = 1 }, 2); }
        var a = Hold(Flat(), new() { Dir = 1, Dash = true }, 18); var r = Hold(Flat(), new() { Dir = 1 }, 18);
        Check(a.x - r.x > 60 && a.dashes == 0, $"dash gains {a.x - r.x:F0} units and is spent"); Check(Hold(a, new() { Dir = 1 }, 10).dashes == 1, "dash recharges on the ground");
        var j = Hold(Flat(), new() { Jump = true, Hold = true }, 30); for (int i = 0; i < 90 && !j.grounded; i++) j.Step(new() { Down = true }); Check(j.grounded && j.slamT > 0, "ground slam");
        float floor = j.y; Hold(j, new() { Jump = true, Hold = true }, 60); Check(floor - j.y > 280, "slam jump goes higher than a jump");
        var h = Flat(); h.hype = 100; Hold(h, new() { Dir = 1, Rush = true }, 200); Check(h.rush > 0 && h.vx > 700, "bun rush is faster");
        Hold(h, new() { Dir = -1 }, 800); Check(h.rush == 0 && h.hype < 5, "bun rush runs out");

        var x1 = Level.Shuffle(20261221); var x2 = Level.Shuffle(20261221);
        Check(x1.W == x2.W && x1.Tiles.AsSpan().SequenceEqual(x2.Tiles) && !x1.Tiles.AsSpan().SequenceEqual(Level.Shuffle(20261222).Tiles), "the daily run is the same for everyone and changes each day");
        Check(x1.Start.X < 480 && x1.Goldens == 0 && x1.Boss == 0, "endless starts at the start");
        var e = new Sim(x1); Hold(e, new() { Dir = 1, Jump = true, Hold = true }, 30); for (int i = 0; i < 12000 && e.deaths == 0; i++) e.Step(new() { Dir = 1 });
        Check(e.deaths == 1, "endless ends");

        // Daily maps take turns, and each bends one rule that ordinary levels keep.
        var turns = Enumerable.Range(22, 8).Select(d => Level.Today(20261200 + d)).ToList(); var again = Level.Today(20261222);
        Check(Level.Maps.Count == 6 && turns.Take(6).Select(l => l.Name).Distinct().Count() == 6 && turns[6].Name == turns[0].Name && !turns[6].Tiles.AsSpan().SequenceEqual(turns[0].Tiles) && turns[0].Tiles.AsSpan().SequenceEqual(again.Tiles), "six daily maps take turns, in a new order each time and the same for everyone");
        Check(turns.TrueForAll(l => l.Endless && l.Daily && l.Quirk != Quirk.None && l.Goldens == 0 && l.Boss == 0 && l.Flags.Count == 0 && l.W > 3000 && l.Rule.Length is > 20 and < 60) && Level.All.TrueForAll(l => l.Quirk == Quirk.None) && x1.Quirk == Quirk.None, "only daily maps change the rules");
        Sim With(Quirk q, string part = "go") { var l = Level.Single(part); l.Quirk = q; return Hold(new Sim(l), new() { Dir = 1 }, 2); }
        float High(Quirk q) { var s = With(q); float from = s.y, top = from; s.Step(new() { Jump = true, Hold = true }); for (int i = 0; i < 200; i++) { s.Step(new() { Hold = true }); top = Math.Min(top, s.y); } return from - top; }
        var hot = With(Quirk.Hot); hot.combo = 30; hot.comboT = 9; Hold(hot, new() { Dir = 1 }, 60); Check(hot.vx is > 700 and < 730 && Hold(With(Quirk.None), new() { Dir = 1 }, 60).vx == 570, "hot path: a combo makes Bun faster");
        Check(High(Quirk.Moon) > High(Quirk.None) * 1.4f, $"bounce rate: jumps reach {High(Quirk.Moon):F0} instead of {High(Quirk.None):F0}");
        int Dashes(Quirk q) { var s = With(q); s.Events = []; Hold(s, new() { Dir = 1, Jump = true, Hold = true }, 6); for (int i = 0; i < 70; i++) s.Step(new() { Dir = 1, Hold = true, Dash = i % 35 == 0 }); return s.Events.Count(e => e.Kind == Ev.Dash); }
        Check(Dashes(Quirk.Retry) == 2 && Dashes(Quirk.None) == 1, "packet loss: two dashes in one jump");
        int Broken(Quirk q) { var s = With(q, "tree1"); s.rush = 9; s.Events = []; for (int i = 0; i < 700 && s.x < 45 * 48; i++) s.Step(new() { Dir = 1 }); s.rush = 0; Hold(s, new(), 200); return s.broken.Count(v => v); }
        Check(Broken(Quirk.Tree) == With(Quirk.Tree, "tree1").broken.Length && Broken(Quirk.None) < Broken(Quirk.Tree), "tree shaking: one crate brings down the pile");
        var pest = With(Quirk.Bugs, "bug1"); pest.lives = 1; pest.squashed = 1; pest.rush = 30; for (int i = 0; i < 1200 && pest.kills < 5; i++) pest.Step(new() { Dir = 1 });
        Check(pest.kills == 5 && pest.lives == 2 && pest.squashed == 0, "bug bash: six bugs give a life back");
        // Clones must not share state, or the bot and ghosts would lie.
        var c1 = Play(Level.All[0], Route("1-1").Take(900)); var c2 = c1.Clone(); Hold(c2, new() { Dir = 1, Dash = true }, 240); var c3 = Play(Level.All[0], Route("1-1").Take(900));
        Check(c1.x == c3.x && c1.coins == c3.coins && c1.taken.AsSpan().SequenceEqual(c3.taken), "copies are independent");

        var g = new Game(); g.set.Music = .3f; g.set.Hat = 2; g.hats = 7; g.set.Band = 1; g.bands = 3; g.wallet = 777; g.longest = 1234; g.set.Shake = false; g.mute = true;
        var rec = g.Rec("1-2"); rec.Clear = true; rec.Best = 31.25f; rec.Goldens = 5; rec.Score = 9000; rec.Ghost = Squeeze(Route("1-2"));
        var back = new Game(); back.Decode(g.Encode()); var q = back.Rec("1-2");
        Check(back.set.Music == .3f && back.set.Hat == 2 && back.wallet == 777 && back.longest == 1234 && !back.set.Shake && back.mute && q.Clear && q.Best == 31.25f && q.Goldens == 5 && Play(Level.All[1], Expand(q.Ghost)).won, "saves and ghosts round trip");
        var bad = new Game(); bad.Decode("bunrun 2\nstyle 9 9 1 1 -5\nlevel 1-1 1 0 NaN 0 0 -\nlevel\nendless 50 0 0\nlevel 1-3 1 1 20 7 10 !!\n");
        Check(bad.wallet == 0 && bad.longest == 50 && !bad.Rec("1-1").Clear && !bad.Rec("1-3").Clear && bad.Encode().StartsWith("bunrun 2"), "damaged save lines are skipped");
        bad.Decode(""); bad.Decode("garbage"); Check(bad.longest == 50, "a foreign file is ignored");

        // The whole loop as the player meets it: play, win, unlock, spend, race the ghost, run endlessly.
        var m = new Game { readOnly = true, seed = 5 };
        void Run(Func<bool> until, int most) { for (int i = 0; i < most && !until(); i++) m.Advance(1 / 60f); }
        Check(m.Open(0) && !m.Open(1) && m.Open(13), "a new player starts with level one and endless");
        m.Start(Level.All[0]); m.script = Route("1-1"); m.scriptAt = 0; Run(() => m.screen == Screen.Results, 4000); var one = m.Rec("1-1");
        Check(m.screen == Screen.Results && one.Clear && one.Flawless && one.Best is > 21 and < 21.2f && m.Open(1) && !m.Open(2) && m.Stars(Level.All[0]) == 2 && m.wallet == m.sim.coins + 60, "winning unlocks the next level and pays coins");
        Check(m.spoken > 8, $"the narrator spoke {m.spoken} times in one level");
        float best = one.Best; m.Again(); m.script = [.. Enumerable.Repeat((byte)0, 60), .. Route("1-1")]; m.scriptAt = 0; Run(() => m.screen == Screen.Results, 4000);
        Check(m.ghost != null && m.ghost.won && one.Best == best && m.Stars(Level.All[0]) == 2, "the ghost repeats the best run");
        m.set.Assist = true; m.Start(Level.All[1]); m.script = Route("1-2"); m.scriptAt = 0; Run(() => m.screen == Screen.Results, 4000); m.set.Assist = false;
        Check(m.Rec("1-2").Clear && m.Rec("1-2").Best == 0 && m.Rec("1-2").Score == 0, "assist unlocks levels but keeps no records");
        // The narrator over every course: how often he talks, what he repeats and whether he gets cut off.
        int chopped = 0, bounces = 0, remarks = 0, repeats = 0, replies = 0; float airtime = 0, silence = 0; var used = new HashSet<string>();
        foreach (var l in Level.All)
        {
            var n = new Game { readOnly = true, seed = 5 }; n.Start(l); n.script = Route(l.Id); n.scriptAt = 0; int before = 0; float clock = 0, last = 0, gap = 0; string said = ""; var family = new Dictionary<string, float>();
            for (int i = 0; i < 9000 && n.screen != Screen.Results; i++)
            {
                n.Advance(1 / 60f); clock += 1 / 60f; if (n.speaking != null || !n.sim.started) last = clock; gap = Math.Max(gap, clock - last); if (n.spoken == before) continue;
                before = n.spoken; string line = n.speaking, kin = lines[line].Family; used.Add(line); if (line == "bounce") bounces++; if (line == said || family.TryGetValue(kin, out float t0) && clock - t0 < 2) repeats++; if (said == "bounce" && line == "up") replies++; said = line; family[kin] = clock;
                if (Environment.GetEnvironmentVariable("NARRATOR") == "1") Console.WriteLine($"{l.Id} {clock,6:F2} {line}");
            }
            if (Environment.GetEnvironmentVariable("NARRATOR") != null) Console.WriteLine($"{l.Id}: {n.spoken} lines in {clock:F0} s, quiet for {gap:F1} s at most, {n.clipped} cut");
            chopped += n.clipped; remarks += n.spoken; airtime += clock; silence = Math.Max(silence, gap);
        }
        // A player who dies again and again should not hear the same routine every time.
        var poor = new Game { readOnly = true, seed = 5 }; poor.Start(Level.All[0]); poor.script = [.. Enumerable.Range(0, 7200).Select(i => new In { Dir = 1, Jump = i % 95 == 0, Hold = i % 95 < 40, Dash = i % 700 == 650 }.Pack())]; poor.scriptAt = 0;
        int heardOf = 0, groans = 0, pleas = 0, answers = 0; string previous = "";
        for (int i = 0; i < 3600; i++)
        {
            poor.Advance(1 / 60f); if (poor.spoken == heardOf) continue;
            heardOf = poor.spoken; string line = poor.speaking; if (line is "ouch" or "ouch2" or "whoa2") groans++; if (line == "bun") pleas++; if (previous == "bun" && line == "move") answers++; previous = line;
            if (Environment.GetEnvironmentVariable("NARRATOR") == "1") Console.WriteLine($"poor {i / 60f,6:F2} {line}");
        }
        Check(poor.sim.deaths > 12 && groans < poor.sim.deaths * .75f && pleas is > 0 and < 6 && answers > 0, $"{poor.sim.deaths} deaths in a minute get {groans} groans and {pleas} kind words");
        Check(remarks > airtime / 3.2f, $"the narrator says {remarks} lines in {airtime:F0} seconds, at most {silence:F1} s apart"); Check(replies > 0, "he answers his own spring call"); Check(bounces >= 5, $"he calls out {bounces} blocks to bounce off");
        foreach (string line in lines.Keys) if (m.Length(line) is < .2f or > 2) throw new($"no recording of {line}");
        Check(chopped <= 3 && repeats <= 3, $"he is cut off {chopped} times and repeats himself {repeats} times"); Check(used.Count >= 20, $"he uses {used.Count} of {lines.Count} takes");
        m.Leave(); Check(m.screen == Screen.Levels && m.mapAt == 1, "leaving returns to the map"); m.wallet = 100; m.Buy(1, 2, false, 400); Check(m.wallet == 100 && m.set.Hat == 0, "a hat needs enough coins");
        m.Buy(1, 1, false, 100); Check(m.wallet == 0 && m.set.Hat == 1 && m.hats == 3, "buying a hat puts it on");
        m.Endless(false); m.script = [2 | 4, .. Enumerable.Repeat((byte)1, 20000)]; m.scriptAt = 0; int furthest = 0; Run(() => { furthest = Math.Max(furthest, m.Distance); return m.screen == Screen.Results; }, 9000);
        Check(m.screen == Screen.Results && m.longest > 15 && m.longest == furthest, $"an endless run ends with a distance ({m.longest} m)");
        Console.WriteLine("ALL PASSED");
    }

#if RECORD
    /// Solves a course and its golden buns, or one endless chunk, and stores the inputs. Used when editing levels.
    static void Solve(string id)
    {
        int width = 400; if (id.Contains(':')) { var v = id.Split(':'); id = v[0]; width = int.Parse(v[1]); }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        if (id.StartsWith("endless")) { Marathon(Level.Shuffle(int.Parse(id[7..])), id, width); return; }
        if (id.StartsWith("daily")) { var day = Level.Today(int.Parse(id[5..]), 22); Marathon(day, id + " " + day.Name, width); return; }
        if (id.StartsWith("rate_"))
        {
            // How forgiving is one section? A weak search tries it from eight different moments of the hazards' clocks.
            var what = id[5..].Split('+'); var part = Level.Single(what[0]); if (what.Length > 1) part.Quirk = Enum.Parse<Quirk>(what[1]); int won = 0; float slowest = 0; string stuck = "";
            for (int i = 0; i < 8; i++)
            {
                var from = new Sim(part) { clock = i * .37f }; var b = new Bot(part); var run = b.Find(from, part.Finish, part.FinishY, s => s.won, width);
                if (run != null) { won++; slowest = Math.Max(slowest, run.Length / 120f); } else stuck += $" {(b.Best?.x ?? 0) / 48 - 20:F0}";
            }
            Console.WriteLine($"{won}/8 {id[5..]} slowest {slowest:F1}s of {part.W} columns{(stuck != "" ? "  stuck at" + stuck : "")}"); return;
        }
        var level = Level.All.Find(l => l.Id == id) ?? Level.Single(id);
        var bot = new Bot(level); var path = bot.Solve(width);
        if (path == null) { Console.WriteLine($"{id}: STUCK at column {bot.Best?.x / 48:F1} row {bot.Best?.y / 48:F1} of {level.W} hp {bot.Best?.bossHp} ({watch.ElapsedMilliseconds}ms)"); return; }
        var line = $"{id}: {path.Length / 120f:F2}s {level.W} columns"; var buns = new List<string>();
        var sim = new Sim(level); var trail = new List<Sim>();
        foreach (byte b in path) { if (sim.tick % 24 == 0 && sim.grounded) trail.Add(sim.Clone()); sim.Step(In.Unpack(b)); }
        for (int i = 0, g = 0; i < level.Items.Count; i++)
        {
            if (level.Items[i].Kind != ItemKind.Golden) continue;
            var a = level.Items[i]; byte[] detour = null; int k = i;
            foreach (float back in new[] { 600f, 1100f, 1700f, 300f })
            {
                var start = trail.FindLast(s => s.x < a.X - back) ?? trail[0];
                detour = new Bot(level).Find(start, a.X, a.Y + 24, s => s.taken[k], 160, 130);
                if (detour != null) { buns.Add($"{id} {Convert.ToBase64String(Squeeze([.. path.Take(start.tick), .. detour]))}"); break; }
            }
            line += detour != null ? $"  bun{++g}@{a.X / 48:F0}" : $"  BUN{++g}@{a.X / 48:F0} UNREACHED";
        }
        Console.WriteLine($"{line} ({watch.ElapsedMilliseconds}ms)");
        Directory.CreateDirectory("routes"); File.WriteAllBytes($"routes/{id}.bin", Squeeze(path)); File.WriteAllLines($"routes/{id}.txt", buns);
    }
    /// How far can a careful player outrun the chase on an endless course?
    static void Marathon(Level level, string name, int width)
    {
        var sim = new Sim(level); int metres = 0, hard = 0; string note = "";
        while (metres < (level.Daily ? 1100 : 1500))
        {
            float goal = sim.x + 1200; int col = (int)(goal / 48); while (level.At(col, level.H - 1) == T.Air) col++;
            int row = 0; while (row < level.H && level.At(col, row) is not (T.Solid or T.BeltL or T.BeltR)) row++;
            var bot = new Bot(level); var part = bot.Find(sim, col * 48 + 24, row * 48, s => s.x > goal && s.grounded, width, 400);
            if (part == null) { hard++; part = new Bot(level).Find(sim, col * 48 + 24, row * 48, s => s.x > goal && s.grounded, width * 4, 600); }
            if (part == null) { note = $" STUCK near column {bot.Best?.x / 48:F0} from {sim.x / 48:F0} to {col}:{row}"; for (int r = 0; r < level.H; r++) { note += "\n"; for (int c = (int)(sim.x / 48) - 5; c < col + 8; c++) note += level.Items.Exists(i => (int)(i.X / 48) == c && (int)(i.Y / 48) == r) ? 'o' : level.Foes.Exists(i => (int)(i.X / 48) == c && (int)(i.Y / 48) == r) ? 'e' : level.Plats.Exists(p => c * 48 >= p.X && c * 48 < p.X + p.W && (int)(p.Y / 48) == r) ? '=' : level.Vents.Exists(v => v / 48 == c) && r == level.H - 1 ? 'j' : ".#x^><"[(int)level.At(c, r)]; } break; }
            foreach (byte b in part) sim.Step(In.Unpack(b)); metres = (int)((sim.x - level.Start.X) / 48);
        }
        Console.WriteLine($"{name}: {metres} m in {sim.time:F0}s, chase {(sim.x - sim.chaseX) / 48:F0} m behind, lives {sim.lives}, {hard} hard spots{note}");
    }
#endif
}
