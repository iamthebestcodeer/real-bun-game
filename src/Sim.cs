using static System.MathF;

enum Ev : byte
{
    Start, Jump, WallJump, Land, Dash, Slam, SlamLand, SlamJump, Coin, Star, Golden, Box, Stomp, Smash, Crate, Spring, Orb, Flag,
    Hurt, Respawn, Near, Crumble, JetWarn, LaserWarn, RushReady, Rush, RushEnd, Tier, ComboEnd, LavaBounce, Chase, ChaseOver, LongJump,
    BossWake, BossTell, BossSlam, BossHit, BossDie, BossShot, Finish, Drop, Shot, Deflect, ExtraLife
}
record struct Event(Ev Kind, float X, float Y, int N = 0);

struct In
{
    public int Dir; public bool Jump, Hold, Down, Dash, Rush;
    /// Bits 0-2 match the replay format of the first release.
    public readonly byte Pack() => (byte)((Dir > 0 ? 1 : 0) | (Jump ? 2 : 0) | (Hold ? 4 : 0) | (Dir < 0 ? 8 : 0) | (Down ? 16 : 0) | (Dash ? 32 : 0) | (Rush ? 64 : 0));
    public static In Unpack(byte b) => new() { Dir = (b & 1) - (b >> 3 & 1), Jump = (b & 2) != 0, Hold = (b & 4) != 0, Down = (b & 16) != 0, Dash = (b & 32) != 0, Rush = (b & 64) != 0 };
}

/// The whole game state, advanced 120 times a second. No drawing, sound or randomness in here.
sealed class Sim
{
    public const float Dt = 1f / 120, RunSpeed = 570, RushSpeed = 740, DashSpeed = 1150, DashTime = .16f, RushTime = 6, Body = 56, Half = 21;
    public readonly Level L;
    public float x, y, vx, vy, prevX, prevY, clock, time, takeoffX, walk;
    public float coyote, buffer, drop, dead, dashT, dashCd, dashBuf, wallT, lockT, slamT, rush, hype, comboT, guard;
    public bool grounded, face = true, started, won, launch, slam, wasDown, assist;
    public int wallSide, dashes = 1, dashDir, ride = -1, checkpoint = -1, combo, bestCombo, coins, score, goldens, deaths, tick, kills, lives = 3;
    public bool[] taken, gone, near, pend, broken;
    public float[] crumble;
    public int[] shotGone;
    public float chaseX = float.MinValue;
    public List<Event> Events;
    /// Crates that are about to break because a neighbour did (tree shaking only).
    List<(int C, int R, int At)> fuse = [];
    public int squashed; // Bugs towards the next extra life (bug bash only).
    public const int LifeBugs = 6;
    int Dashes => L.Quirk == Quirk.Retry ? 2 : 1;
    /// How much faster a combo makes Bun on the hot path, from 0 to 1.
    public float Heat => L.Quirk == Quirk.Hot ? Math.Min(combo, 30) / 30f : 0;

    public Sim(Level level)
    {
        L = level;
        taken = new bool[L.Items.Count]; gone = new bool[L.Foes.Count];
        near = new bool[L.Foes.Count + L.Vents.Count + L.Lasers.Count]; pend = new bool[near.Length];
        broken = new bool[L.Crates]; crumble = new float[L.Plats.Count]; shotGone = new int[L.Foes.Count];
        bossHp = bossMax = L.Boss switch { 1 => 4, 2 => 6, _ => 0 };
        Spawn();
    }
    public Sim Clone()
    {
        var s = (Sim)MemberwiseClone();
        s.taken = (bool[])taken.Clone(); s.gone = (bool[])gone.Clone(); s.near = (bool[])near.Clone(); s.pend = (bool[])pend.Clone();
        s.broken = (bool[])broken.Clone(); s.crumble = (float[])crumble.Clone(); s.shotGone = (int[])shotGone.Clone(); s.shots = (Bullet[])shots.Clone();
        s.Events = null; if (fuse.Count > 0 || L.Quirk == Quirk.Tree) s.fuse = [.. fuse];
        return s;
    }
    void Emit(Ev e, float px, float py, int n = 0) => Events?.Add(new(e, px, py, n));
    void Emit(Ev e, int n = 0) => Events?.Add(new(e, x, y, n));

    void Spawn()
    {
        (x, y) = checkpoint < 0 ? L.Start : L.Flags[checkpoint];
        prevX = takeoffX = x; prevY = y; vx = vy = buffer = drop = dashT = dashCd = dashBuf = wallT = lockT = slamT = rush = 0;
        face = grounded = true; launch = slam = false; coyote = .09f; dashes = Dashes; ride = -1; combo = 0; comboT = 0;
        // Anything a route may depend on comes back. Pickups stay collected.
        Array.Clear(gone); Array.Clear(broken); Array.Clear(crumble); Array.Clear(pend); Array.Clear(shots);
        for (int i = 0; i < taken.Length; i++) if (L.Items[i].Kind == ItemKind.Orb) taken[i] = false;
        chaseX = x >= L.ChaseFrom && x < L.ChaseTo ? x - 640 : float.MinValue;
        if (L.Boss > 0 && bossHp > 0) { bossHp = Math.Min(bossMax, bossHp + (deaths > 0 ? 1 : 0)); bossState = Boss.Asleep; bossX = L.BossX; bossY = L.FloorY - 430; bossT = 0; bossHurt = 0; attack = 0; }
    }
    void Hurt(bool force = false)
    {
        if (dead > 0 || !force && (assist || rush > 0 || guard > 0)) return;
        if (L.Endless && lives > 1 && x - 20 > chaseX)
        {
            lives--; guard = 1.4f; vy = y > L.Lava(x) - 60 ? -1150 : -640; launch = true; grounded = slam = false; ride = -1; dashT = 0; dashes = Dashes; hype *= .7f;
            if (y > L.Lava(x)) y = L.Lava(x);
            if (combo > 4) Emit(Ev.ComboEnd, combo);
            combo = 0; Emit(Ev.Hurt, 1); return;
        }
        deaths++; dead = .62f; hype *= .5f;
        if (combo > 4) Emit(Ev.ComboEnd, combo);
        combo = 0; Emit(Ev.Hurt);
    }

    // C libraries round sines differently. Plain arithmetic keeps runs identical on Windows, Linux and the web.
    static float Sin(float v)
    {
        double q = v / (2 * Math.PI); q -= Math.Floor(q);
        double sign = 1; if (q >= .5) { q -= .5; sign = -1; }
        if (q > .25) q = .5 - q;
        double a = q * 2 * Math.PI, s = a * a;
        return (float)(sign * a * (1 - s / 6 * (1 - s / 20 * (1 - s / 42 * (1 - s / 72 * (1 - s / 110 * (1 - s / 156 * (1 - s / 210))))))));
    }
    static float Cos(float v) => Sin(v + PI / 2);
    // Hazards and movers, all functions of the clock.
    public static float Cycle(float clock, float pos, float period) => (clock + pos * .0017f) % period;
    public float Jet(int pos)
    {
        float phase = Cycle(clock, pos, 2.8f);
        return phase < 1.75f ? 0 : Sin((phase - 1.75f) * PI / 1.05f) * 195;
    }
    /// 0 while idle, 1 while warning, 2 while firing.
    public int LaserState(float pos) => Cycle(clock, pos, 2.7f) switch { < 1.1f => 0, < 1.7f => 1, _ => 2 };
    public (float X, float Y) FoePos(int i, float t)
    {
        var f = L.Foes[i];
        if (f.Kind == FoeKind.Drone) return (f.X, f.Y + Sin(t * 3 + f.X * .01f) * 49);
        if (f.Kind == FoeKind.Cannon || f.Max - f.Min < 30) return (f.X, f.Y);
        float span = f.Max - f.Min, d = (t * (f.Kind == FoeKind.Spiker ? 70 : 105) + (f.X - f.Min)) % (span * 2);
        return (f.Min + (d < span ? d : span * 2 - d), f.Y);
    }
    public bool FoeRight(int i)
    {
        var f = L.Foes[i]; float span = f.Max - f.Min;
        return span >= 30 && (clock * (f.Kind == FoeKind.Spiker ? 70 : 105) + (f.X - f.Min)) % (span * 2) < span;
    }
    public const float ShotPeriod = 1.9f, ShotSpeed = 360;
    public bool Shot(int i, out float sx, out int id)
    {
        var f = L.Foes[i]; float t = clock + f.X * .0013f; id = (int)(t / ShotPeriod) + 1;
        sx = f.X - 30 - (t % ShotPeriod) * ShotSpeed;
        return sx > f.Min && shotGone[i] != id;
    }
    public (float X, float Y) PlatPos(int i, float t)
    {
        var p = L.Plats[i];
        return p.Kind switch
        {
            PlatKind.MoveH => (p.X + 96 - 96 * Cos(t * 1.55f + p.Phase), p.Y),
            PlatKind.MoveV => (p.X, p.Y - 110 * Sin(t * 1.5f + p.Phase)),
            _ => (p.X, p.Y)
        };
    }
    public bool PlatSolid(int i) => crumble[i] < .7f;

    public bool Solid(int c, int r)
    {
        var t = L.At(c, r);
        return t is T.Solid or T.BeltL or T.BeltR || t == T.Crate && !broken[L.CrateId[r * L.W + c]];
    }
    bool Breakable(int c, int r) => L.At(c, r) == T.Crate && !broken[L.CrateId[r * L.W + c]];
    void Break(int c, int r)
    {
        broken[L.CrateId[r * L.W + c]] = true;
        Emit(Ev.Crate, c * 48 + 24, r * 48 + 24); Score(50, L.Quirk == Quirk.Tree ? 1 : 3);
        if (L.Quirk == Quirk.Tree) foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (Breakable(c + a, r + b)) fuse.Add((c + a, r + b, tick + 5));
    }
    void BurnFuses()
    {
        for (int i = 0; i < fuse.Count; i++)
        {
            var (c, r, at) = fuse[i]; if (tick < at) continue;
            fuse.RemoveAt(i--); if (Breakable(c, r)) Break(c, r);
        }
    }

    /// Tricks extend the combo; the combo multiplies score and fills hype.
    void Score(int points, float juice)
    {
        combo++; comboT = 2.6f; bestCombo = Math.Max(bestCombo, combo);
        score += points * Multiplier;
        if (rush <= 0)
        {
            bool ready = hype >= 100;
            hype = Min(100, hype + juice);
            if (!ready && hype >= 100) Emit(Ev.RushReady);
        }
        int tier = Tier(combo);
        if (tier > Tier(combo - 1)) Emit(Ev.Tier, tier);
    }
    public static int Tier(int combo) => combo switch { < 6 => 0, < 14 => 1, < 25 => 2, < 40 => 3, < 60 => 4, _ => 5 };
    public int Multiplier => 1 + Tier(combo);
    void Kill(int i, float ex, float ey, Ev how)
    {
        gone[i] = true; near[i] = true; kills++; dashes = Dashes;
        if (L.Quirk == Quirk.Bugs && ++squashed >= LifeBugs) { squashed = 0; if (lives < 3) { lives++; Emit(Ev.ExtraLife, ex, ey); } }
        Emit(how, ex, ey, combo + 1); Score(200, 8);
    }

    public void Step(In input)
    {
        prevX = x; prevY = y;
        if (won || !started && input.Dir == 0 && !input.Jump && !input.Dash) return;
        clock += Dt; tick++;
        if (dead > 0)
        {
            if (L.Endless && dead <= Dt * 2) return; // The run ends where Bun fell.
            dead -= Dt; time += Dt; // Dying costs time.
            if (dead <= 0) { dead = 0; Spawn(); Emit(Ev.Respawn); }
            return;
        }
        if (!started) { started = true; Emit(Ev.Start); }
        time += Dt; guard -= Dt; drop -= Dt; dashCd -= Dt; wallT -= Dt; lockT -= Dt; slamT -= Dt;
        if (comboT > 0 && (comboT -= Dt) <= 0) { if (combo > 4) Emit(Ev.ComboEnd, combo); combo = 0; }
        if (combo == 0 && hype < 100 && rush <= 0) hype = Max(0, hype - 3 * Dt);
        if (rush > 0) { hype = 100 * rush / RushTime; if ((rush -= Dt) <= 0) { rush = 0; hype = 0; Emit(Ev.RushEnd); } }
        else if (input.Rush && hype >= 100) { rush = RushTime; dashes = Dashes; Emit(Ev.Rush); }

        int dir = input.Dir;
        if (input.Jump) buffer = .115f;
        if (grounded) coyote = .09f;
        if (dir != 0 && lockT <= 0) face = dir > 0;
        if (ride >= 0 && grounded)
        {
            var (ax, ay) = PlatPos(ride, clock - Dt); var (bx, by) = PlatPos(ride, clock);
            x += bx - ax; y += by - ay;
        }

        dashBuf = input.Dash ? .1f : dashBuf - Dt;
        if (dashBuf > 0 && dashes > 0 && dashCd <= 0 && dashT <= 0)
        {
            dashDir = dir != 0 ? dir : wallT > 0 && !grounded ? -wallSide : face ? 1 : -1;
            dashT = DashTime; dashCd = L.Quirk == Quirk.Retry ? .24f : .45f; dashes--; dashBuf = 0; face = dashDir > 0; slam = launch = false;
            vx = dashDir * DashSpeed; vy = 0; Emit(Ev.Dash, dashDir);
        }
        else if (dashT > 0 && (dashT -= Dt) <= 0) vx = dashDir * 680;
        float top = rush > 0 ? RushSpeed : RunSpeed + 150 * Heat;
        if (dashT <= 0)
        {
            float rate = lockT > 0 ? 900 : grounded ? 5100 : 3350;
            // Speed earned from a dash or a spring bleeds off slowly while you keep going.
            if (Abs(vx) > top && Sign(vx) == dir) rate = grounded ? 1900 : 420;
            vx += Math.Clamp(dir * top - vx, -Dt * rate, Dt * rate);
        }

        if (buffer > 0 && coyote > 0)
        {
            if (input.Down && grounded && CanDrop()) { drop = .16f; vy = 120; Emit(Ev.Drop); }
            else
            {
                takeoffX = x; vy = slamT > 0 ? -1290 : -1060; launch = slamT > 0;
                Emit(slamT > 0 ? Ev.SlamJump : Ev.Jump);
                if (dashT > 0) { dashT = 0; vx = Math.Clamp(vx, -790, 790); }
            }
            grounded = false; coyote = buffer = slamT = 0; ride = -1; wasDown = input.Down;
        }
        else if (buffer > 0 && wallT > 0 && !grounded)
        {
            vx = -wallSide * 640; vy = -1010; lockT = .15f; face = wallSide < 0; takeoffX = x; launch = slam = false;
            buffer = wallT = 0; dashT = 0; Emit(Ev.WallJump, wallSide);
        }
        if (input.Down && !wasDown && !grounded && dashT <= 0 && !slam) { slam = true; launch = false; vy = 1350; vx *= .35f; Emit(Ev.Slam); }
        wasDown = input.Down;

        buffer -= Dt; coyote -= Dt;
        float prev = y;
        foreach (var f in L.Fans)
            if (Abs(f.X - x) < 52 && y < f.Y + 2 && y > f.Y - 500)
            {
                slam = false; launch = true; grounded = false;
                vy = Max(vy - 6400 * Dt, -640); if (dashT <= 0) dashes = Dashes;
            }
        if (dashT <= 0)
        {
            if (vy >= 0) launch = false;
            if (L.Quirk == Quirk.Moon) vy = Min(slam ? 1650 : 900, vy + Dt * (vy < 0 && !input.Hold && !launch ? 3600 : 1560));
            else vy = Min(slam ? 1650 : 1280, vy + Dt * (vy < 0 && !input.Hold && !launch ? 5100 : 2280));
        }

        if (fuse.Count > 0) BurnFuses();
        MoveX(input);
        y += vy * Dt;
        if (y < L.Ceiling) { y = L.Ceiling; vy = 0; }
        bool was = grounded; float impact = vy;
        grounded = false; int oldRide = ride; ride = -1;
        Land(prev);
        if (vy < 0) Bump();
        if (grounded)
        {
            launch = false; if (dashT <= 0) dashes = Dashes;
            if (!was) Touchdown(impact);
            walk += Abs(vx) * Dt * .036f;
            int under = (int)(y / 48 + .5f);
            float belt = L.At((int)(x / 48), under) switch { T.BeltR => 210, T.BeltL => -210, _ => 0 };
            if (belt != 0) Shift(belt * Dt);
        }

        for (int i = 0; i < crumble.Length; i++)
            if (crumble[i] > 0 && (crumble[i] += Dt) > 3.2f && !(Abs(x - L.Plats[i].X - L.Plats[i].W / 2) < 90 && Abs(y - L.Plats[i].Y - 30) < 70)) crumble[i] = 0;

        float lava = L.Lava(x);
        if (y > lava)
        {
            if (rush > 0 || assist) { y = lava; vy = -1120; launch = true; slam = false; dashes = Dashes; Emit(Ev.LavaBounce); }
            else { Hurt(true); if (dead > 0) return; }
        }
        Hazards(); if (dead > 0) return;
        Pickups(); FoeContacts(prev); if (dead > 0) return;
        if (L.Boss > 0) { BossStep(prev); if (dead > 0) return; }
        Chase(); if (dead > 0) return;

        if (checkpoint + 1 < L.Flags.Count && x >= L.Flags[checkpoint + 1].X && Abs(y - L.Flags[checkpoint + 1].Y) < 620)
        {
            checkpoint++; Emit(Ev.Flag, L.Flags[checkpoint].X, L.Flags[checkpoint].Y, checkpoint); Score(500, 10);
        }
        if (x >= L.Finish && (L.Boss == 0 || bossHp <= 0)) { won = true; Emit(Ev.Finish); }
    }

    bool CanDrop()
    {
        for (int i = 0; i < L.Plats.Count; i++)
        {
            var p = L.Plats[i]; if (p.Style == 0) continue;
            var (px, py) = PlatPos(i, clock);
            if (Abs(py - y) < 1 && x >= px - 20 && x <= px + p.W + 20) return true;
        }
        return false;
    }
    void Shift(float dx)
    {
        float old = x; x += dx;
        if (Blocked(x, y)) x = old;
    }
    /// Is any solid tile inside the body, standing at (px, py)?
    bool Blocked(float px, float py)
    {
        int a = (int)Floor((px - Half) / 48), b = (int)Floor((px + Half - .01f) / 48), c = (int)Floor((py - Body) / 48), d = (int)Floor((py - 1) / 48);
        for (int r = c; r <= d; r++) for (int k = a; k <= b; k++) if (Solid(k, r)) return true;
        return false;
    }
    void MoveX(In input)
    {
        x = Math.Clamp(x + vx * Dt, 32, L.Finish);
        if (bossState != Boss.Asleep && bossHp > 0) x = Math.Clamp(x, L.ArenaL + 80, L.ArenaR - 80);
        if (L.Tiles.Length == 0) return;
        int side = vx > 0 ? 1 : vx < 0 ? -1 : input.Dir;
        if (side == 0) return;
        int col = (int)Floor((x + side * Half) / 48), lo = (int)Floor((y - Body) / 48), hi = (int)Floor((y - 1) / 48);
        bool hit = false; int first = int.MaxValue;
        for (int r = lo; r <= hi; r++)
        {
            if (!Solid(col, r)) continue;
            if (Breakable(col, r) && (dashT > 0 || rush > 0)) { Break(col, r); dashes = Dashes; continue; }
            hit = true; first = Math.Min(first, r);
        }
        if (hit)
        {
            // Clip up onto a ledge that was missed by a hair instead of stopping dead.
            float ledge = first * 48;
            if (first == hi && vy >= -200 && y - ledge < 20 && !Blocked(x, ledge)) { y = ledge; vy = 0; return; }
            x = side > 0 ? col * 48 - Half - .01f : (col + 1) * 48 + Half + .01f;
            if (Abs(vx) > 20) vx = 0;
            dashT = 0;
        }
        else if (!Touching(input.Dir, out col)) return;
        else side = input.Dir;
        if (!grounded && !slam)
        {
            wallSide = side; wallT = .11f;
            if (vy > 185 && input.Dir == side) vy = Max(185, vy - 9000 * Dt);
        }
    }
    bool Touching(int dir, out int col)
    {
        col = (int)Floor((x + dir * (Half + 3)) / 48);
        return dir != 0 && !grounded && Solid(col, (int)Floor((y - 28) / 48));
    }
    void Land(float prev)
    {
        if (vy < 0) return;
        for (int i = 0; i < L.Plats.Count; i++)
        {
            var p = L.Plats[i];
            if (x + 260 < p.X || x - 260 > p.X + p.W || drop > 0 && p.Style != 0) continue;
            if (p.Kind == PlatKind.Static)
            {
                if (x + 21 > p.X && x - 21 < p.X + p.W && prev <= p.Y && y >= p.Y) { grounded = true; y = p.Y; vy = 0; }
                continue;
            }
            if (!PlatSolid(i)) continue;
            var (px, py) = PlatPos(i, clock); var (_, old) = PlatPos(i, clock - Dt);
            if (x + 21 > px && x - 21 < px + p.W && prev <= Max(py, old) + 1.5f && y >= py - .5f)
            {
                grounded = true; y = py; vy = 0; ride = i;
                if (p.Kind == PlatKind.Crumble && crumble[i] == 0) { crumble[i] = Dt; Emit(Ev.Crumble, px + p.W / 2, py); }
            }
        }
        if (L.Tiles.Length == 0) return;
        int row = (int)Floor(y / 48), a = (int)Floor((x - Half + 1) / 48), b = (int)Floor((x + Half - 1) / 48);
        float top = row * 48;
        if (prev > top + .01f) return;
        bool hit = false;
        for (int c = a; c <= b; c++)
        {
            if (!Solid(c, row)) continue;
            if (slam && Breakable(c, row)) { Break(c, row); vy = 1000; dashes = Dashes; continue; }
            hit = true;
        }
        if (hit) { grounded = true; y = top; vy = 0; ride = -1; }
    }
    void Bump()
    {
        if (L.Tiles.Length == 0) return;
        int row = (int)Floor((y - Body) / 48), a = (int)Floor((x - Half + 1) / 48), b = (int)Floor((x + Half - 1) / 48);
        bool hit = false;
        for (int c = a; c <= b; c++)
        {
            if (!Solid(c, row)) continue;
            if (Breakable(c, row) && vy < -250) { Break(c, row); vy *= .4f; }
            hit = true;
        }
        if (!hit) return;
        foreach (int nudge in new[] { 9, -9, 18, -18 }) if (!Blocked(x + nudge, y)) { x += nudge; return; }
        y = (row + 1) * 48 + Body; vy = Max(vy, 0); launch = false;
    }
    void Touchdown(float impact)
    {
        if (slam)
        {
            slam = false; slamT = .17f; Emit(Ev.SlamLand);
            for (int i = 0; i < gone.Length; i++)
            {
                var (ex, ey) = FoePos(i, clock);
                if (!gone[i] && L.Foes[i].Kind is FoeKind.Walker or FoeKind.Spiker && Abs(ex - x) < 135 && Abs(ey + 24 - y) < 60) Kill(i, ex, ey, Ev.Smash);
            }
            return;
        }
        Emit(Ev.Land, (int)impact);
        float far = x - takeoffX;
        if (far > 380) { Emit(Ev.LongJump, (int)far); if (far > 640) Score(150, 6); }
        takeoffX = x;
    }

    void Hazards()
    {
        for (int k = 0; k < L.Vents.Count; k++)
        {
            int v = L.Vents[k]; if (Abs(v - x) > 750) continue;
            float phase = Cycle(clock, v, 2.8f), h = Jet(v), floor = L.Bottom(v) - 42;
            if (phase >= 1.12f && phase < 1.12f + Dt && Abs(v - x) < 400) Emit(Ev.JetWarn, v, floor);
            bool inside = h > 15 && Abs(x - v) < 35 && y > floor - h;
            if (inside) { Hurt(); if (dead > 0) return; }
            Near(L.Foes.Count + k, h > 60 && Abs(x - v) < 75 && y > floor - h - 45);
        }
        for (int k = 0; k < L.Lasers.Count; k++)
        {
            var z = L.Lasers[k]; if (Abs(z.X - x) > 900) continue;
            float phase = Cycle(clock, z.X, 2.7f);
            if (phase >= 1.1f && phase < 1.1f + Dt) Emit(Ev.LaserWarn, z.X, z.Bottom);
            bool span = y > z.Top && y - Body < z.Bottom, on = LaserState(z.X) == 2;
            if (on && span && Abs(x - z.X) < 26) { if (dashT <= 0) Hurt(); if (dead > 0) return; }
            Near(L.Foes.Count + L.Vents.Count + k, on && span && Abs(x - z.X) < 70);
        }
        if (L.Tiles.Length > 0)
        {
            int c = (int)Floor(x / 48), r = (int)Floor((y - 1) / 48);
            if (vy >= 0 && L.At(c, r) == T.Spike && y > r * 48 + 22) Hurt();
        }
        foreach (var (sx, sy) in L.Springs)
            if (Abs(sx - x) < 46 && vy >= 0 && y > sy - 44 && y <= sy + 2 && prevY <= sy - 20)
            {
                vy = L.Quirk == Quirk.Moon ? slam ? -1500 : -1300 : slam ? -1720 : -1480; launch = true; grounded = slam = false; ride = -1; dashes = Dashes; dashT = 0; y = sy - 44; takeoffX = x;
                Emit(Ev.Spring, sx, sy); Score(50, 4);
            }
    }
    /// Brushing past something dangerous counts once you are clear of it.
    void Near(int i, bool close)
    {
        if (near[i]) return;
        if (close) pend[i] = true;
        else if (pend[i]) { pend[i] = false; near[i] = true; Emit(Ev.Near); Score(150, 9); }
    }
    void Pickups()
    {
        float reach = rush > 0 ? 170 : 45;
        for (int i = 0; i < L.Items.Count; i++)
        {
            var a = L.Items[i]; if (taken[i] || Abs(a.X - x) > reach) continue;
            if (a.Kind == ItemKind.Orb ? Abs(a.X - x) > 52 || y < a.Y - 30 || y > a.Y + 90 : y < a.Y - 17 - (reach - 45) || y > a.Y + 77 + (reach - 45)) continue;
            switch (a.Kind)
            {
                case ItemKind.Orb:
                    // Refills the dash and gives a hop, so orbs chain into a path.
                    dashes = Dashes; dashCd = 0; dashT = 0; slam = false; vx = Math.Clamp(vx, -790, 790); vy = Min(vy, -700); launch = true; grounded = false; ride = -1; Emit(Ev.Orb, a.X, a.Y); Score(50, 3); break;
                case ItemKind.Golden: goldens |= 1 << GoldenIndex(i); Emit(Ev.Golden, a.X, a.Y); Score(2000, 25); break;
                default:
                    int n = a.Kind switch { ItemKind.Star => 10, ItemKind.Box => 3, _ => 1 };
                    coins += n; Emit(a.Kind == ItemKind.Star ? Ev.Star : a.Kind == ItemKind.Box ? Ev.Box : Ev.Coin, a.X, a.Y, combo); Score(n * 20, n == 1 ? 1.6f : 7); break;
            }
            taken[i] = true;
        }
    }
    public int GoldenIndex(int item) { int n = 0; for (int i = 0; i < item; i++) if (L.Items[i].Kind == ItemKind.Golden) n++; return n; }

    void FoeContacts(float prev)
    {
        for (int i = 0; i < L.Foes.Count; i++)
        {
            var f = L.Foes[i]; if (gone[i] || Abs(f.X - x) > 1000) continue;
            if (f.Kind == FoeKind.Cannon)
            {
                if (Shot(i, out float sx, out int id) && Abs(sx - x) < 60)
                {
                    bool over = y > f.Y - 16 && y < f.Y + 66;
                    if (over && Abs(sx - x) < 34)
                    {
                        if (dashT > 0 || rush > 0 || slam) { shotGone[i] = id; Emit(Ev.Deflect, sx, f.Y); Score(150, 6); }
                        else if (vy > 0 && prev <= f.Y + 12) { shotGone[i] = id; vy = -820; dashes = Dashes; Emit(Ev.Deflect, sx, f.Y); Score(150, 6); }
                        else { Hurt(); if (dead > 0) return; }
                    }
                }
                continue;
            }
            var (ex, ey) = FoePos(i, clock);
            float dx = Abs(ex - x);
            Near(i, dx < 78 && y > ey - 50 && y < ey + 108);
            if (dx > 45 || y < ey - 17 || y > ey + 77) continue;
            if (rush > 0 || dashT > 0) { Kill(i, ex, ey, Ev.Smash); continue; }
            if (slam) { Kill(i, ex, ey, Ev.Smash); slam = false; vy = -900; launch = true; continue; }
            bool spiky = f.Kind == FoeKind.Spiker;
            if (!spiky && vy >= 0 && prev <= ey + 12) { vy = -820; grounded = false; ride = -1; takeoffX = x; Kill(i, ex, ey, Ev.Stomp); continue; }
            if (dx > (spiky ? 40 : 36) || y < ey - 8 || y > ey + 66) continue;
            Hurt(); if (dead > 0) return;
        }
    }
    void Chase()
    {
        if (chaseX == float.MinValue)
        {
            if (x > L.ChaseFrom && x < L.ChaseTo) { chaseX = x - 900; Emit(Ev.Chase); }
            return;
        }
        if (x >= L.ChaseTo) { chaseX = float.MinValue; Emit(Ev.ChaseOver); Score(500, 15); return; }
        float speed = L.Endless ? Min(540, L.ChaseSpeed + time * 1.9f) : L.ChaseSpeed;
        chaseX = Max(chaseX + speed * Dt, x - 860);
        if (x - 14 < chaseX) Hurt(true);
    }

    // Bosses
    public enum Boss : byte { Asleep, Intro, Hover, Tell, Drop, Stuck, Rise, Wind, ChargeTell, Charge, RainMove, Rain, Sink, Dying }
    public Boss bossState;
    public int bossHp, bossMax, attack, bossDir = 1, repeats;
    public float bossX, bossY, bossV, bossT, bossHurt, waveX, waveT = 9;
    public struct Bullet { public float X, Y, V, Life; }
    public Bullet[] shots = new Bullet[18];
    public float BossHalf => L.Boss == 1 ? 96 : 82;
    public float BossTall => L.Boss == 1 ? 150 : 138;
    void Go(Boss s, float t = 0) { bossState = s; bossT = t; }

    void BossStep(float prev)
    {
        waveT += Dt; bossHurt -= Dt;
        for (int i = 0; i < shots.Length; i++)
        {
            ref var b = ref shots[i]; if (b.Life <= 0) continue;
            b.Life -= Dt; b.V = b.Life > 2.25f ? 0 : Min(680, b.V + 2600 * Dt); b.Y += b.V * Dt;
            if (b.Y > L.FloorY - 8) { b.Life = 0; continue; }
            if (Abs(b.X - x) < 34 && y > b.Y - 16 && y - 60 < b.Y)
            {
                if (dashT > 0 || rush > 0) { b.Life = 0; Emit(Ev.Deflect, b.X, b.Y); Score(150, 6); }
                else { Hurt(); if (dead > 0) return; }
            }
        }
        if (bossHp <= 0) return;
        if (bossState == Boss.Asleep)
        {
            if (x > L.ArenaL + 260) { Go(Boss.Intro, 1.1f); Emit(Ev.BossWake, bossX, bossY); }
            return;
        }
        bossT -= Dt;
        int hurt = bossMax - bossHp; float mid = (L.ArenaL + L.ArenaR) / 2, high = L.FloorY - 430;
        bool angry = bossHp <= bossMax / 2;
        switch (bossState)
        {
            case Boss.Intro: if (bossT <= 0) Next(); break;
            case Boss.Hover:
                bossX += Math.Clamp(x + vx * .22f - bossX, -(430 + hurt * 45) * Dt, (430 + hurt * 45) * Dt);
                bossX = Math.Clamp(bossX, L.ArenaL + 150, L.ArenaR - 150);
                bossY += (high - bossY) * Min(1, 8 * Dt);
                if (bossT <= 0) { Go(Boss.Tell, repeats > 0 ? .34f : .5f); Emit(Ev.BossTell, bossX, bossY); }
                break;
            case Boss.Tell: if (bossT <= 0) { bossV = 200; Go(Boss.Drop); } break;
            case Boss.Drop:
                bossV += 5200 * Dt; bossY += bossV * Dt;
                if (bossY >= L.FloorY)
                {
                    bossY = L.FloorY; waveX = bossX; waveT = 0; Emit(Ev.BossSlam, bossX, bossY);
                    Go(Boss.Stuck, repeats-- > 0 ? .3f : 1.7f);
                }
                break;
            case Boss.Stuck:
                if (bossT <= 0) { if (repeats >= 0 && L.Boss == 1 && angry) Go(Boss.Rise, .35f); else Go(Boss.Rise, .6f); }
                break;
            case Boss.Rise:
                bossY += (high - bossY) * Min(1, 9 * Dt);
                if (bossT <= 0) { if (repeats >= 0) Go(Boss.Hover, .45f); else Next(); }
                break;
            case Boss.Wind:
                {
                    float side = bossDir > 0 ? L.ArenaL + 170 : L.ArenaR - 170;
                    bossX += (side - bossX) * Min(1, 7 * Dt); bossY += (L.FloorY - bossY) * Min(1, 7 * Dt);
                    if (bossT <= 0) { bossY = L.FloorY; Go(Boss.ChargeTell, .55f); Emit(Ev.BossTell, bossX, bossY); }
                    break;
                }
            case Boss.ChargeTell: if (bossT <= 0) Go(Boss.Charge); break;
            case Boss.Charge:
                bossX += bossDir * (880 + hurt * 40) * Dt;
                if (bossDir > 0 ? bossX > L.ArenaR - 165 : bossX < L.ArenaL + 165)
                {
                    bossDir = -bossDir; Emit(Ev.BossSlam, bossX, bossY);
                    if (repeats-- > 0) { Go(Boss.ChargeTell, .5f); Emit(Ev.BossTell, bossX, bossY); }
                    else Go(Boss.Stuck, 1.8f);
                }
                break;
            case Boss.RainMove:
                bossX += (mid - bossX) * Min(1, 6 * Dt); bossY += (high - 20 - bossY) * Min(1, 6 * Dt);
                if (bossT <= 0) { Go(Boss.Rain, 2.7f); Emit(Ev.BossTell, bossX, bossY); }
                break;
            case Boss.Rain:
                {
                    // Curtains of nulls sweep across with one gap that moves.
                    int before = (int)((bossT + Dt) / .45f), now = (int)(bossT / .45f);
                    if (before != now)
                    {
                        int gap = (now * 2 + attack) % 6;
                        for (int k = 0, n = 0; k < 6; k++)
                        {
                            if (k == gap || k == (gap + 1) % 6 || (k + now) % 2 == 0) continue;
                            while (n < shots.Length && shots[n].Life > 0) n++;
                            if (n == shots.Length) break;
                            shots[n] = new() { X = L.ArenaL + 130 + (L.ArenaR - L.ArenaL - 260) * (k + .5f) / 6, Y = high - 60, Life = 2.7f };
                        }
                        Emit(Ev.BossShot, bossX, bossY);
                    }
                    if (bossT <= 0) Go(Boss.Sink, .7f);
                    break;
                }
            case Boss.Sink:
                bossY += (L.FloorY - bossY) * Min(1, 9 * Dt);
                if (bossT <= 0) { bossY = L.FloorY; repeats = -1; Go(Boss.Stuck, 1.9f); }
                break;
        }
        // Shock waves roll out from every slam.
        if (waveT < 1.15f && y > L.FloorY - 34)
            for (int s = -1; s <= 1; s += 2) if (Abs(waveX + s * (BossHalf + 560 * waveT) - x) < 24) { Hurt(); if (dead > 0) return; }

        float dx = x - bossX; bool touch = Abs(dx) < BossHalf + 16 && y > bossY - BossTall && y - Body < bossY;
        if (!touch || bossHurt > 0) return;
        bool above = vy > 0 && prev <= bossY - BossTall + 26;
        if (bossState is Boss.Stuck or Boss.Sink && (above || dashT > 0 || slam || rush > 0))
        {
            bossHp--; bossHurt = .8f; dashT = 0; slam = false; dashes = Dashes; launch = true; grounded = false; ride = -1;
            vy = -880; vx = (dx < 0 ? -1 : 1) * 420; lockT = .16f; repeats = -1;
            Emit(Ev.BossHit, bossX, bossY - BossTall / 2, bossHp); Score(1000, 20);
            if (bossHp <= 0) { bossState = Boss.Dying; Array.Clear(shots); waveT = 9; Emit(Ev.BossDie, bossX, bossY - BossTall / 2); Score(5000, 40); }
            else Go(Boss.Rise, .7f);
        }
        else if (above) { vy = -760; dashes = Dashes; launch = true; }
        else if (bossState is Boss.Stuck or Boss.Intro) { x = bossX + (dx < 0 ? -1 : 1) * (BossHalf + 16); if (Sign(vx) != Sign(dx)) vx = 0; }
        else Hurt();
    }
    void Next()
    {
        bool angry = bossHp <= bossMax / 2; attack++;
        repeats = -1;
        if (L.Boss == 1) { repeats = angry ? 1 : 0; Go(Boss.Hover, angry ? .8f : 1.1f); return; }
        switch (attack % (angry ? 3 : 2))
        {
            case 1: bossDir = x > bossX ? 1 : -1; if (Abs(x - (bossDir > 0 ? L.ArenaL : L.ArenaR)) < 420) bossDir = -bossDir; repeats = angry ? 1 : 0; Go(Boss.Wind, .8f); break;
            case 2: repeats = 1; Go(Boss.Hover, .8f); break;
            default: Go(Boss.RainMove, .8f); break;
        }
    }
}
