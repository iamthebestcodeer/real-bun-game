/// Finds a way through any course by beam search over real inputs, using nothing a player could not do.
/// The tests use it to prove that every level, golden bun and endless chunk can be reached.
sealed class Bot(Level level)
{
    sealed record Node(Sim S, Node Parent, byte First, byte Rest);
    const int Hold = 8;
    static readonly byte[] moves = [
        1, 1 | 4, 1 | 2 | 4, 1 | 32, 1 | 4 | 32, 8, 8 | 4, 8 | 2 | 4, 8 | 32, 0, 4, 1 | 16, 16, 2 | 4
    ];
    /// Steps to the goal from every open cell, ignoring gravity.
    int[] Field(int gc, int gr)
    {
        int W = level.W, H = level.H; var d = new int[W * H]; Array.Fill(d, 1 << 20);
        var q = new PriorityQueue<int, int>(); d[gr * W + gc] = 0; q.Enqueue(gr * W + gc, 0);
        while (q.TryDequeue(out int n, out int cost))
        {
            if (cost > d[n]) continue;
            int c = n % W, r = n / W;
            foreach (var (dc, dr) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int a = c + dc, b = r + dr; if (a < 0 || b < 0 || a >= W || b >= H) continue;
                var t = level.At(a, b); if (t is T.Solid or T.BeltL or T.BeltR) continue;
                if ((b + 1) * 48 >= level.Base[a] || level.At(a, b - 1) is T.Solid or T.BeltL or T.BeltR) continue; // Bun is taller than one tile
                int e = cost + (t == T.Crate ? 3 : 2) + (dr != 0 ? 1 : 0); if (e < d[b * W + a]) { d[b * W + a] = e; q.Enqueue(b * W + a, e); }
            }
        }
        return d;
    }
    public byte[] Find(Sim from, float gx, float gy, Func<Sim, bool> done, int width = 160, int limit = 1500)
    {
        int[] field = level.Tiles.Length == 0 ? null : Field((int)(gx / 48), (int)((gy - 24) / 48));
        float Far(Sim s)
        {
            float d;
            if (field == null) d = gx - s.x;
            else
            {
                int c = Math.Clamp((int)(s.x / 48), 0, level.W - 1), r = Math.Clamp((int)((s.y - 24) / 48), 0, level.H - 1);
                d = field[r * level.W + c] * 24;
                if (c + 1 < level.W && field[r * level.W + c + 1] < field[r * level.W + c]) d -= s.x % 48;
            }
            if (level.Boss > 0 && s.bossHp > 0)
            {
                d = s.bossHp * 4000 + (s.bossState == Sim.Boss.Asleep ? 9000 + Math.Abs(s.x - level.BossX) : 0);
                if (s.bossState is Sim.Boss.Stuck or Sim.Boss.Sink or Sim.Boss.Rise) d += Math.Abs(s.x - s.bossX) * .6f;
                else d += Math.Abs(Math.Abs(s.x - s.bossX) - 330) * .15f;
            }
            return d - Math.Abs(s.vx) * .04f - (s.grounded ? 10 : 0);
        }
        List<Node> beam = [new(from.Clone(), null, 0, 0)], next = [];
        var seen = new HashSet<(int, int, int, int)>(); var crowd = new Dictionary<int, int>(); float best = float.MaxValue; int stall = 0;
        for (int layer = 0; layer < limit; layer++)
        {
            next.Clear();
            foreach (var n in beam)
                foreach (byte m in moves)
                {
                    if ((m & 32) != 0 && n.S.dashes == 0) continue;
                    if ((m & 2) != 0 && n.S.coyote <= 0 && n.S.wallT <= 0 && !n.S.grounded) continue;
                    if (m >= 16 && m < 32 && n.S.grounded) continue;
                    var s = n.S.Clone(); byte rest = (byte)(m & ~(2 | 32));
                    bool lost = false;
                    for (int t = 0; t < Hold; t++)
                    {
                        s.Step(In.Unpack(t == 0 ? m : rest));
                        if (s.dead > 0 || s.lives < n.S.lives) { lost = true; break; }
                        if (done(s))
                        {
                            var path = new List<byte>();
                            for (int k = t; k >= 0; k--) path.Add(k == 0 ? m : rest);
                            for (var p = n; p.Parent != null; p = p.Parent) { for (int k = 1; k < Hold; k++) path.Add(p.Rest); path.Add(p.First); }
                            path.Reverse(); return [.. path];
                        }
                    }
                    if (!lost) next.Add(new(s, n, m, rest));
                }
            if (next.Count == 0) return null;
            next.Sort((a, b) => Far(a.S).CompareTo(Far(b.S)));
            seen.Clear(); crowd.Clear(); beam = [];
            float lead = Far(next[0].S);
            if (lead < best - 20) { best = lead; stall = 0; } else if (++stall > (level.Boss > 0 ? 400 : 75)) return null;
            foreach (var n in next)
            {
                if (beam.Count >= width) break;
                // Spread out along the course, so one doomed leap cannot take the whole search with it.
                int column = (int)n.S.x / 48; crowd.TryGetValue(column, out int here);
                if (here >= Math.Max(10, width / 12)) continue;
                if (seen.Add(((int)n.S.x / 14, (int)n.S.y / 14, (int)n.S.vy / 260, n.S.dashes * 2 + (n.S.vx > 0 ? 1 : 0)))) { beam.Add(n); crowd[column] = here + 1; }
            }
            Best = beam[0].S;
        }
        return null;
    }
    public Sim Best;
    public byte[] Solve(int width = 160) => Find(new Sim(level), level.Finish, level.FinishY, s => s.won, width);
}
