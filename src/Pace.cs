using Raylib_cs;
using static Raylib_cs.Raylib;
/// Shows finished frames and decides when the next one starts.
partial class Game
{
    float frameT; double shown;
#if BROWSER
    static void Present() => EndDrawing();
#else
    double polled, nap, limit = 1, drift, usual; int frames, lateAt;
    double cycle;
    /// How long the screen shows a frame. Asking the system is slow, so it is asked rarely.
    double Period()
    {
        if (frames % 600 == 0 || IsWindowResized()) { int rate = GetMonitorRefreshRate(GetCurrentMonitor()); cycle = 1.0 / (rate < 24 ? 60 : Math.Min(rate, 500)); }
        return cycle;
    }
    /// Waits before reading the controls instead of after, so a key press is on screen sooner.
    void Present()
    {
        if (IsKeyPressed(KeyboardKey.F12)) TakeScreenshot($"screenshot{frames}.png");
        Rlgl.DrawRenderBatchActive(); double work = GetTime() - polled; SwapScreenBuffer();
        double t = GetTime(), gap = t - shown, period = Period(); shown = t; frames++;
        // How much of the screen's cycle can be slept away. The rest is a margin for this frame's work, and grows after a late one.
        usual = Math.Max(work, usual + (work - usual) * .02); bool synced = gap > period * .8, late = gap > period * 1.4;
        // One late frame can be anybody's fault. A second within two seconds means the wait is too long.
        if (late && nap > 0 && frames - lateAt is > 2 and < 120) { limit = Math.Max(0, nap - .0015); nap = limit; lateAt = 0; } else if (late) lateAt = frames;
        if (!synced && gap < period * .5) nap = Math.Max(0, nap - .001);
        else if (!late) { limit = Math.Min(1, limit + .000005); nap = Math.Clamp(nap + .0001, 0, Math.Max(0, Math.Min(limit, period - usual - .004))); }
        double wait = nap, rest = 0;
        if (script == null || Demo) rest = IsWindowMinimized() || IsWindowHidden() ? .1 : !IsWindowFocused() ? 1 / 30.0 : screen == Screen.Pause ? 1 / 62.0 : 0;
        rest = Math.Max(rest, 1 / 240.0);
        if (rest > period) wait = Math.Max(wait, rest - period * .5 - work); else if (!synced) wait = Math.Max(wait, rest - work);
        if (wait > .0002) WaitTime(wait);
        PollInputEvents(); polled = GetTime();
        // Frames appear at whole steps of the screen, so movement is timed in whole steps too. Any error is paid back slowly.
        double whole = Math.Round(gap / period) * period; bool steady = whole > 0 && gap < .1 && Math.Abs(gap - whole) < period * .3;
        if (steady) { drift += gap - whole; double back = Math.Clamp(drift * .05, -.0003, .0003); drift -= back; frameT = (float)(whole + back); } else { drift = 0; frameT = (float)gap; }
        PaceLog(gap, work, nap);
    }
#if RECORD
    static readonly StreamWriter paceLog = Environment.GetEnvironmentVariable("PACE") is { Length: > 0 } f ? new(f) { AutoFlush = true } : null;
    void PaceLog(double gap, double work, double nap) => paceLog?.WriteLine($"{gap * 1000:F3} {work * 1000:F3} {nap * 1000:F3} {frameT * 1000:F3} {screen}");
#else
    static void PaceLog(double gap, double work, double nap) { }
#endif
#endif
}
