using Raylib_cs;
using static Raylib_cs.Raylib;
using static System.MathF;
/// Turns simulation events into sound, particles, camera kicks and narration.
partial class Game
{
    static readonly string[] TierName = ["", "NICE!", "GREAT!", "BUNTASTIC!", "BLAZING FAST!", "BUNSTOPPABLE!"];
    Sim sim, ghost; byte[] ghostKeys = []; int ghostAt;
    readonly List<byte> tape = [];
    float springX, springT, won, deathT, hold, slow = 1, cardT, tierT, hurtFlash, hypeShown, scoreShown, coinT, rushHint;
    int tierShown, worldShown; bool tainted, newBest, newRecord; string banner = ""; float bannerT;
    void Begin(Level l)
    {
        sim = new Sim(l) { Events = [], assist = set.Assist }; tainted = set.Assist; tape.Clear(); sim.lives = 3;
        ghost = null; ghostAt = 0; var r = Rec(l);
        if (!l.Endless && screen != Screen.Title && r.Ghost.Length > 0) 
        {
            // A course may have changed since the best run was saved. A ghost that would no longer make it is dropped.
            ghostKeys = Expand(r.Ghost); var check = new Sim(l); foreach (byte key in ghostKeys) check.Step(In.Unpack(key));
            if (check.won) ghost = new Sim(l); else r.Ghost = [];
        }
        Hush(); rested.Clear(); coinRun = 0; Array.Clear(bits); Array.Clear(popups); Array.Clear(after);
        won = deathT = hold = shakeT = kick = rushMix = springT = tierT = hurtFlash = hypeShown = scoreShown = bannerT = 0; slow = 1; cardT = 2.6f; squash = squashV = 0;
        newBest = newRecord = false; leg = 0; worldShown = l.World; jump = dash = rushKey = false; lag = 0; blend = 1;
        if (visible) KeepLayers(l.World);
        PlaceTail(); MoveCamera(0, true);
    }
    /// One simulation tick with everything that follows from it.
    void Tick(In input)
    {
        bool live = sim.started || input.Dir != 0 || input.Jump || input.Dash;
        if (live && !sim.won && !sim.L.Endless && screen == Screen.Play) tape.Add(input.Pack());
        sim.Step(input);
        if (ghost != null && sim.started && ghostAt < ghostKeys.Length) ghost.Step(In.Unpack(ghostKeys[ghostAt++]));
        foreach (var e in sim.Events) Happen(e);
        sim.Events.Clear();
        if (sim.started && sim.grounded && Abs(sim.vx) > 200 && sim.tick % 9 == 0) Emit(0, sim.x - 22 * Sign(sim.vx), sim.y - 3, 1, sim.L.World == 3 ? White : new Color(190, 170, 240, 255), 40, 9, .35f, -60, 20);
        if (sim.wallT > 0 && !sim.grounded && sim.vy > 100 && sim.tick % 7 == 0) Emit(0, sim.x + sim.wallSide * 20, sim.y - 20, 1, White, 40, 7, .3f, -60, 20);
        if (sim.rush > 0 && sim.tick % 4 == 0) Emit(1, sim.x - 20, sim.y - Rnd(10, 70), 1, Hue(now * 400), 90, 13, .5f, 100, 20);
        if (sim.Heat > .15f && sim.grounded && Abs(sim.vx) > 500 && sim.tick % 5 == 0) Emit(1, sim.x - 18 * Sign(sim.vx), sim.y - 6, 1 + (int)(sim.Heat * 2), rand.Next(2) == 0 ? Orange : Gold, 130, 10 + 6 * sim.Heat, .4f, -260, 60);
        if (sim.slam && sim.tick % 4 == 0) Emit(2, sim.x + Rnd(-18, 18), sim.y - 50, 1, BandColor, 40, 9, .25f, 0, 100);
    }
    void Shake(float amount, float zap = 0) { shakeT = Max(shakeT, amount); kick = Max(kick, zap); }
    void Happen(Event e)
    {
        float x = e.X, y = e.Y; bool title = screen == Screen.Title;
        switch (e.Kind)
        {
            case Ev.Start: Say(3, "start"); break;
            case Ev.Jump: Fx("jump", .6f, Rnd(.97f, 1.04f)); squashV += 5.5f; Emit(0, x, y, 5, White, 120, 9, .32f, -40, 10); break;
            case Ev.SlamJump: Fx("spring", .7f, 1.15f); squashV += 9; Ring(x, y, 90, Blue); Emit(0, x, y, 9, White, 200, 11, .4f, -40, 10); if (!Fighting) Say(1, "up", "up2"); break;
            case Ev.WallJump: Fx("wall"); squashV += 5; Emit(0, x + e.N * 20, y - 30, 7, White, 150, 9, .32f, -40, 10); break;
            case Ev.Land: { float f = Min(1, e.N / 1200f); Fx("land", .2f + .5f * f, 1.1f - .2f * f); squashV -= 3 + 7 * f; Emit(0, x, y - 2, 3 + (int)(6 * f), White, 90 + 130 * f, 9, .35f, -30, 6); break; }
            case Ev.Drop: Fx("wall", .4f, 1.2f); break;
            case Ev.Dash: Fx("dash", .8f, Rnd(.96f, 1.05f)); squashV -= 6; kick = Max(kick, .35f); Ring(x, y - 40, 74, BandColor, .28f); Emit(2, x, y - 40, 9, BandColor, 330, 9, .3f, 0, 0); if (sim.L.World == 2) Say(1, "clean", "clean2"); break;
            case Ev.Slam: Fx("dash", .6f, .7f); squashV += 8; break;
            case Ev.SlamLand: Fx("slam"); squashV -= 13; Shake(.62f, .4f); Ring(x, y - 6, 150, White, .4f); Emit(0, x, y - 4, 16, White, 330, 14, .5f, -40, 10); Emit(5, x, y - 6, 9, Dim, 380, 13, .6f, 1300, 260); break;
            case Ev.Coin: Fx("coin", .55f, 1 + Min(e.N, 24) * .028f, x); coinT = .25f; Emit(4, x, y, 1, Gold, 0, 22, .22f, 0, 0); Emit(1, x, y, 5, Gold, 190, 8, .4f, 300, 60); coinRun++; coinRest = .4f; break;
            case Ev.Star: Fx("star"); coinT = .3f; Ring(x, y, 110, Gold); Emit(1, x, y, 20, Gold, 380, 12, .7f, 300, 90); Pop("+10", x, y - 30, 30, Gold); Say(1, "love", "love2"); break;
            case Ev.Box: Fx("box"); coinT = .3f; Emit(5, x, y, 9, Pink, 300, 13, .6f, 1100, 200); Emit(1, x, y, 8, Gold, 260, 9, .5f, 300, 90); Pop("+3", x, y - 26, 26, Gold); Say(1, "nice"); break;
            case Ev.Golden:
                Fx("golden"); hold = .1f; Shake(.3f, .7f); Ring(x, y, 220, Gold, .6f); Ring(x, y, 130, White, .4f); Emit(1, x, y, 36, Gold, 520, 14, 1, 260, 120); Pop("GOLDEN BUN!", x, y - 60, 44, Gold, 1.6f); Say(2, "love2", "nice3", "love"); break;
            case Ev.Stomp or Ev.Smash:
                Fx(e.Kind == Ev.Stomp ? "stomp" : "smash", .9f, 1 + Min(e.N, 20) * .015f, x); hold = Max(hold, .035f); Shake(.34f, .3f); squashV += 7; Ring(x, y, 95, Orange, .3f);
                Emit(5, x, y, 12, new Color(228, 72, 74, 255), 420, 14, .7f, 1300, 220); Emit(1, x, y, 7, Gold, 300, 10, .45f, 300, 80); Pop(e.Kind == Ev.Stomp ? "SQUASHED!" : "FIXED!", x, y - 40, 27, White); Say(1, "nice", "love", "nice2"); break;
            case Ev.Crate: Fx("crate", .8f, Rnd(.9f, 1.1f), x); Shake(.24f, .15f); Emit(5, x, y, 13, new Color(206, 140, 82, 255), 420, 16, .7f, 1400, 240); Emit(0, x, y, 4, White, 120, 14, .4f, 0, 10); Say(1, "clean", "clean2"); break;
            case Ev.Spring: Fx("spring"); squashV += 11; springX = x; springT = .5f; Ring(x, y - 40, 100, Blue); Emit(2, x, y - 40, 12, Blue, 360, 9, .5f, 500, 200);
                // He answers his own call, or names the spring when it surprised him.
                if (Since("bounce") < 3) Say(3, "up"); else if (Danger(x, y)) Say(1, "spring2", "spring"); else Say(1, "spring", "up", "up2");
                break;
            case Ev.Orb: Fx("orb"); Ring(x, y, 95, Blue); Emit(2, x, y, 12, Blue, 320, 9, .45f, 0, 0); break;
            case Ev.Flag: Fx("flag"); Emit(1, x, y - 60, 26, Blue, 460, 12, .8f, 300, 140); Ring(x, y - 60, 160, Blue, .5f); Pop("CHECKPOINT!", x, y - 160, 34, Blue, 1.4f); Say(3, "flag"); break;
            case Ev.Hurt:
                later = [];
                Fx(y > sim.L.Lava(x) - 4 ? "splash" : "hit"); hurtFlash = .4f; Shake(1, 1); hold = .07f; Emit(5, x, y - 40, 22, White, 520, 15, .8f, 1100, 240); Emit(1, x, y - 40, 14, BandColor, 420, 12, .7f, 500, 200); Ring(x, y - 40, 150, Pink, .4f);
                if (e.N == 1) { Pop($"{sim.lives} LEFT", x, y - 110, 32, Pink, 1.2f); Groan(); }
                else { deathT = .62f; Groan(); }
                break;
            case Ev.Respawn: Fx("respawn", .6f); PlaceTail(); Ring(x, y - 40, 120, Blue, .4f); squashV += 8; 
                if (sim.deaths % 3 == 1) Say(1, "move");
                else if (sim.deaths % 3 == 0 && Since("bun") > 12)
                {
                    float wait = speaking != null ? speakT + .1f : 0; Say(2, "bun"); if (speaking == "bun" || queued == "bun") Later(wait + Length("bun") + .3f, 2, "move");
                }
                break;
            case Ev.ExtraLife: Fx("star"); coinT = .3f; Ring(x, y, 200, Mint, .5f); Emit(1, x, y, 26, Mint, 480, 13, .8f, 260, 120); Pop("EXTRA LIFE!", x, y - 76, 40, Mint, 1.4f); Say(2, "love2", "nice3"); break;
            case Ev.Near: Fx("near"); Pop("CLOSE CALL!", x, y - 110, 27, Blue); kick = Max(kick, .3f); Say(1, "whoa", "whoa2"); break;
            case Ev.LongJump: if (sim.L.Classic && e.N > 540) Say(1, "clean"); if (e.N > 640) { Pop("LONG JUMP!", x, y - 110, 27, Mint); Later(.25f, 1, "love", "nice2"); } break;
            case Ev.Crumble: Fx("crack", .7f, 1, x); Emit(5, x, y + 20, 5, Dim, 160, 9, .5f, 1200, 0); break;
            case Ev.JetWarn: Fx("warn", .6f, 1, x); break;
            case Ev.LaserWarn: Fx("laser", .45f, 1, x); break;
            case Ev.RushReady: Fx("ready"); rushHint = 6; Pop("RUSH READY!", x, y - 130, 34, Gold, 1.3f); Say(1, "nice2"); break;
            case Ev.Rush: Fx("rush"); rushHint = 0; Shake(.8f, 1); hold = .09f; Ring(x, y - 40, 420, Gold, .7f); Ring(x, y - 40, 260, White, .5f); Emit(1, x, y - 40, 44, Gold, 760, 17, 1, 200, 100); Banner("BUN RUSH!"); Say(4, "move2"); break;
            case Ev.RushEnd: Fx("rushend", .7f); break;
            case Ev.Tier: Fx("tier", .8f, 1 + e.N * .09f); tierShown = e.N; tierT = 1.5f; kick = Max(kick, .4f); Emit(1, x, y - 50, 12, TierColor[e.N], 420, 12, .7f, 200, 90);
                switch (e.N) { case 1: Say(1, "nice"); break; case 2: Say(2, "love", "nice"); break; case 3: Say(2, "nice2", "love2"); break; case 4: Say(2, "love2", "nice3"); break; default: Say(3, "nice3"); break; } break;
            case Ev.ComboEnd: break;
            case Ev.LavaBounce: Fx("splash", .7f, 1.4f); Emit(4, x, y, 6, Orange, 300, 24, .5f, 400, 260); Shake(.3f); Say(1, "whoa2"); break;
            case Ev.Chase: Fx("alarm"); Shake(.7f, .8f); Banner("GARBAGE COLLECTOR!"); Say(3, "move2"); break;
            case Ev.ChaseOver: Fx("star"); Banner("ESCAPED!"); Say(2, "love2", "nice3"); break;
            case Ev.BossWake: Fx("alarm"); Shake(.8f, .8f); Banner(sim.L.Boss == 1 ? "LEGACY BUNDLER" : "SEGFAULT"); bossHits = 0; Say(3, "watch"); break;
            case Ev.BossTell: Fx("warn", .8f, .7f, x); if (sim.bossState == Sim.Boss.ChargeTell) Say(1, "move", "warn"); else Say(1, "warn", "whoa"); break;
            case Ev.BossSlam: Fx("boom"); Shake(1, .7f); Ring(x, y, 260, Orange, .4f); Emit(5, x, y - 10, 18, Dim, 620, 18, .8f, 1500, 330); Emit(0, x, y, 14, White, 420, 20, .6f, 0, 20); if (Abs(x - sim.x) < 330) Say(1, "whoa2", "whoa"); break;
            case Ev.BossHit: Fx("bosshit"); hold = .12f; Shake(.9f, 1); Ring(x, y, 280, White, .45f); Emit(5, x, y, 26, Pink, 720, 18, .9f, 1200, 260); Emit(1, x, y, 16, Gold, 560, 14, .8f, 300, 90); Pop(e.N > 0 ? "BONK!" : "UNINSTALLED!", x, y - 100, 46, Gold, 1.2f); 
                // He warms up with every hit. The last one belongs to BossDie.
                if (e.N > 0) switch (bossHits++) { case 0: Say(2, "nice", "love"); break; case 1: Say(2, "love", "nice"); break; case 2: Say(2, "nice2", "love2"); break; case 3: Say(2, "love2", "nice2"); break; default: Say(2, "nice3", "love2"); break; }
                break;
            case Ev.BossDie: Fx("bossdie", .88f); deathT = 2.2f; slow = .3f; Shake(1.2f, 1); Say(3, "finale"); break;
            case Ev.BossShot: Fx("shot", .7f, .8f, x); break;
            case Ev.Deflect: Fx("deflect"); Ring(x, y, 80, Pink, .3f); Emit(2, x, y, 10, Pink, 360, 9, .4f, 0, 0); Say(1, "love", "nice"); break;
            case Ev.Finish: won = .001f; slow = .45f; Fx("finish"); Shake(.4f, .6f); Emit(1, x, y - 60, 60, Gold, 800, 16, 1.4f, 340, 200); Ring(x, y - 60, 400, Blue, .7f); 
                if (sim.L.Boss == 0 && sim.deaths == 0) Say(3, "finale"); else Say(3, "nice3", "love2");
                if (rand.Next(3) == 0) Later(3.6f, 2, "love");
                break;
        }
    }
    /// A string of quick deaths should not become a string of whoas.
    void Groan()
    {
        if (Since("death") < 2.5f) return;
        rested["death"] = now; if (Since("whoa2") > 12) Say(4, "ouch", "ouch2", "whoa2"); else Say(4, "ouch", "ouch2");
    }
    /// Something nasty waits where a spring sends the bun.
    bool Danger(float x, float y)
    {
        for (int i = 0; i < sim.L.Foes.Count; i++) if (!sim.gone[i] && sim.FoePos(i, sim.clock) is var (fx, fy) && Abs(fx - x) < 420 && fy < y - 60 && fy > y - 700) return true;
        return sim.L.Lasers.Exists(z => Abs(z.X - x) < 420 && z.Top < y - 60);
    }
    void Banner(string text) { banner = text; bannerT = 1.9f; }

    /// Everything that moves with real time, not simulation time.
    void Animate(float dt)
    {
        lamp += (430 + 6 * Math.Min(sim.combo, 40) + 260 * rushMix - lamp) * Min(1, dt * 4);
        now += dt; rushMix += Math.Clamp((sim.rush > 0 ? 1 : 0) - rushMix, -dt * 3, dt * 6); kick = Max(0, kick - dt * 3.2f);
        slow = Min(1, slow + dt * .7f); springT -= dt; cardT -= dt; tierT -= dt; bannerT -= dt; hurtFlash -= dt; coinT -= dt; rushHint -= dt;
        hypeShown += (sim.hype - hypeShown) * Min(1, dt * 10); scoreShown += (sim.score - scoreShown) * Min(1, dt * 9);
        if (deathT > 0)
        {
            deathT -= dt;
            if (sim.bossState == Sim.Boss.Dying && rand.NextSingle() < dt * 13)
            {
                float bx = sim.bossX + Rnd(-90, 90), by = sim.bossY - Rnd(10, 140); Fx("boom", .4f, Rnd(1.1f, 1.6f)); Shake(.45f); Ring(bx, by, 90, Orange, .3f); Emit(4, bx, by, 3, Orange, 160, 30, .4f, 0, 0); Emit(5, bx, by, 7, Pink, 520, 14, .8f, 1200, 200);
                if (deathT < .35f) { deathT = 0; Emit(1, sim.bossX, sim.bossY - 70, 50, Gold, 900, 18, 1.3f, 260, 160); Ring(sim.bossX, sim.bossY - 70, 480, White, .7f); }
            }
        }
        if (won > 0) { won += dt; if (won > 1.9f && screen == Screen.Play) Finish(); }
        AnimateBun(dt); MoveParticles(dt); MoveCamera(dt);
        if (sim.L.Endless && screen == Screen.Play)
        {
            // The scenery changes every 600 metres. Its art arrives in small pieces beforehand.
            // A daily map keeps its own.
            int next = sim.L.World % 4 + 1; float part = Distance % 600;
            if (part > 300 && visible && !sim.L.Daily) Fetch(next);
            if (Distance / 600 > leg) { leg = Distance / 600; if (!sim.L.Daily) KeepLayers(sim.L.World = leg % 4 + 1); kick = 1; hurtFlash = 0; Fx("tier"); Banner($"{Distance} M!"); Say(2, "love2", "nice3", "nice2"); }
            if (sim.deaths > 0 && screen == Screen.Play) { overT += dt; if (overT > 1.3f) Finish(); } else overT = 0;
        }
    }
    float overT; int bonus, leg, day;
    int Distance => Math.Max(0, (int)((sim.x - sim.L.Start.X) / 48));
    static int Today => int.Parse(DateTime.UtcNow.ToString("yyyyMMdd"));
    /// Banks the run and opens the results.
    void Finish()
    {
        var l = sim.L; bonus = 0; resultT = 0; starsRung = 0;
        if (l.Endless)
        {
            int d = Distance;
            if (!tainted)
            {
                if (daily) { if (dailyDay != day) { dailyDay = day; dailyBest = 0; } newRecord = d > dailyBest; dailyBest = Math.Max(d, dailyBest); }
                newRecord |= d > longest && !daily; longest = Math.Max(d, longest);
            }
        }
        else
        {
            var r = Rec(l); int stars = Stars(l), buns = System.Numerics.BitOperations.PopCount((uint)r.Goldens); r.Clear = true; r.Goldens |= sim.goldens;
            if (!tainted)
            {
                newRecord = sim.score > r.Score; r.Score = Math.Max(r.Score, sim.score); r.Flawless |= sim.deaths == 0;
                if (r.Best == 0 || sim.time < r.Best) { newBest = true; r.Best = sim.time; r.Ghost = []; }
                if (r.Ghost.Length == 0) r.Ghost = Squeeze(tape);
            }
            // First-time stars and golden buns pay for the wardrobe.
            bonus = 30 * (Stars(l) - stars) + 20 * (System.Numerics.BitOperations.PopCount((uint)r.Goldens) - buns);
        }
        wallet = Math.Min(9999999, wallet + sim.coins + bonus); SaveProgress(); Go(Screen.Results); FetchNext();
    }
}
