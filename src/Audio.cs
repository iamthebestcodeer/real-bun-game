using Raylib_cs;
using static Raylib_cs.Raylib;
using static System.MathF;
partial class Game
{
    volatile bool audio; bool mute;
    readonly Dictionary<string, Sound> sounds = [];
    readonly Dictionary<string, float> heard = [];
    static readonly string[] effects = ["alarm", "back", "boom", "bossdie", "bosshit", "box", "coin", "crack", "crate", "dash", "deflect", "deny", "finish", "flag", "golden",
        "hit", "jump", "land", "laser", "move", "near", "orb", "ready", "respawn", "rush", "rushend", "select", "shot", "slam", "smash", "splash", "spring", "star", "stomp", "tier", "wall", "warn"];
    static readonly string[] songs = ["title", "select", "start", "jungle", "cloud", "prod", "rush", "boss", "ending"];
    readonly Music[] tracks = new Music[9]; readonly float[] levels = new float[9];
    // What the mixer wants from each song. Below zero means stopped.
    readonly float[] loud = new float[9], speed = new float[9]; readonly bool[] opened = new bool[9]; int lastSong; volatile bool leaving;
    void LoadAudio()
    {
        Array.Fill(loud, -1);
#if BROWSER
        OpenAudio();
#else
        // Sound loads while the title is already up. Afterwards this thread keeps the music fed, however long a frame takes.
        new Thread(() => { OpenAudio(); while (audio && !leaving) { FeedMusic(); Thread.Sleep(5); } }) { IsBackground = true, Name = "Music" }.Start();
#endif
    }
    void OpenAudio()
    {
        InitAudioDevice(); if (!IsAudioDeviceReady()) return;
#if RECORD
        TapAudio();
#endif
        foreach (string s in effects) sounds[s] = LoadSound($"assets/{s}.wav");
        foreach (var s in lines) voice[s.Key] = LoadSound($"assets/voice/{s.Key}.wav");
        audio = true;
    }
    void FeedMusic()
    {
        for (int i = 0; i < tracks.Length; i++)
        {
            float v = Volatile.Read(ref loud[i]);
            if (v < 0) { if (opened[i] && IsMusicStreamPlaying(tracks[i])) StopMusicStream(tracks[i]); continue; }
            if (!opened[i]) { tracks[i] = LoadMusicStream($"assets/{songs[i]}.ogg"); opened[i] = true; }
            SetMusicVolume(tracks[i], v); SetMusicPitch(tracks[i], speed[i]);
            if (!IsMusicStreamPlaying(tracks[i])) PlayMusicStream(tracks[i]);
            UpdateMusicStream(tracks[i]);
        }
    }
    /// Goes quiet and leaves the device to the system. Closing it can hang forever when an ALSA device has stalled.
    void CloseAudio() { leaving = true; if (audio) { Hush(); SetMasterVolume(0); } }
    void Fx(string name, float volume = 1, float pitch = 1, float px = float.NaN)
    {
#if RECORD
        if (cues != null) { Cue(name, volume, pitch, px); return; }
#endif
        if (!audio || mute || set.Sound <= 0 || Demo && name is not ("move" or "select" or "back")) return;
        // The same effect twice within a frame or two only gets louder, not better.
        if (heard.TryGetValue(name, out float last) && now - last < .03f) return;
        heard[name] = now; var s = sounds[name];
        if (speaking != null && name is "dash" or "shot" or "spring" or "bosshit" or "boom") volume *= .75f;
        SetSoundVolume(s, volume * set.Sound * (speaking != null ? .55f : .85f)); SetSoundPitch(s, pitch);
        SetSoundPan(s, float.IsNaN(px) ? .5f : Math.Clamp(.5f - (px - camX - VW / 2) / VW * .5f, .2f, .8f));
        PlaySound(s);
    }

    string Song()
    {
        if (screen == Screen.Title || screen == Screen.Settings && overlayFrom == Screen.Title) return "title";
        switch (screen)
        {
            case Screen.Levels or Screen.Wardrobe: return "select";
            case Screen.Credits: return "ending";
        }
        if (sim.L.Classic) return sim.checkpoint >= 2 ? "boss" : sim.checkpoint >= 0 ? "rush" : "start";
        if (sim.L.Boss > 0 && sim.bossHp <= 0) return screen == Screen.Results ? "select" : sim.L.World switch { 2 => "jungle", _ => "prod" };
        return sim.L.Music;
    }
    void MixMusic(float dt)
    {
        if (!audio) return;
        int active = Array.IndexOf(songs, Song()); if (Here($"assets/{songs[active]}.ogg")) lastSong = active; else active = lastSong; duck = Math.Clamp(duck + dt * (speaking != null || duckHold > 0 ? 18 : -2), 0, 1);
        for (int i = 0; i < tracks.Length; i++)
        {
            levels[i] += Math.Clamp((i == active ? 1 : 0) - levels[i], -dt * .9f, dt * .9f);
            if (levels[i] <= 0 && i != active) { Volatile.Write(ref loud[i], -1); continue; }
            float v = Sqrt(levels[i]) * set.Music * (mute ? 0 : 1) * (screen == Screen.Pause || overlayFrom == Screen.Pause ? .2f : .62f - .27f * duck);
            if (sim.dead > 0) v *= .6f;
            speed[i] = screen == Screen.Play ? 1 + .055f * rushMix - (sim.dead > 0 ? .12f : 0) : 1; Volatile.Write(ref loud[i], v);
        }
#if BROWSER
        FeedMusic();
#endif
    }

    // The narrator. Every clip is his recorded voice; the numbered ones are cut-up, pitched and echoed takes of it.
    // Takes of one sentence form a family that rests together, because the ear hears them as the same line.
    record Line(string Caption, string Family, float Rest);
    static readonly Dictionary<string, Line> lines = new()
    {
        ["start"] = new("ALL RIGHT, LITTLE BUN, LET'S MOVE!", "start", 0), ["flag"] = new("CHECKPOINT HIT!", "flag", 0), ["finale"] = new("WHOA! NICE! LOVE IT! NIIICE!", "finale", 0),
        ["bounce"] = new("BOUNCE OFF THE TYPESCRIPT BLOCK HERE!", "bounce", 14), ["spring"] = new("SPRING!", "spring", 6), ["spring2"] = new("SPRING! WHOA!", "spring", 6),
        ["coins"] = new("GRAB THOSE COINS!", "coins", 8), ["coins2"] = new("GRA-GRA-GRAB THOSE COINS!", "coins", 8),
        ["clean"] = new("CLEAN BREAK THROUGH NODE_MODULES!", "clean", 18), ["clean2"] = new("CLEAN BREAK THROUGH NODE_MODULES!!", "clean", 18),
        ["up"] = new("AND UP WE GO!", "up", 7), ["up2"] = new("A-AND UP WE GO!", "up", 7),
        ["nice"] = new("NICE!", "nice", 5), ["nice2"] = new("N-N-N-NICE!", "nice", 5), ["nice3"] = new("NICE! NICE! NICE! NICE!", "nice", 5),
        ["love"] = new("LOVE IT!", "love", 6), ["love2"] = new("L-LOVE IT!", "love", 6),
        ["watch"] = new("WHOA! WATCH THE ERROR BLOCK!", "whoa", 4), ["warn"] = new("WHOA! WATCH!", "whoa", 4), ["whoa"] = new("WHOA!", "whoa", 4), ["whoa2"] = new("WHOA! WHOA! WHOAAA!", "whoa", 4),
        ["ouch"] = new("WHOA... WHOA...", "ouch", 0), ["ouch2"] = new("WHOA...", "ouch", 0),
        ["move"] = new("LET'S MOVE!", "move", 8), ["move2"] = new("WHOA! LET'S MOVE!!", "move", 8), ["bun"] = new("LITTLE BUN...", "bun", 10), ["ride"] = new("RIDE THE CODE!", "ride", 20)
    };
    readonly Dictionary<string, Sound> voice = [];
    readonly Dictionary<string, float> rested = [], length = [];
    string speaking, queued, caption; string[] later = []; float duck, duckHold, quiet, captionT, captionAge, speakT, queueT, patience, fade, laterT; int spoken, rank, laterRank, coinRun, bossHits; float coinRest;
    const float Never = -99, Cut = .035f;
    void Hush()
    {
        if (speaking != null && audio) StopSound(voice[speaking]);
        speaking = queued = null; later = []; quiet = fade = 0;
    }
    /// How long a line takes. Read from the file, so it is the same with and without a sound card.
    float Length(string line) => length.TryGetValue(line, out float s) ? s : length[line] = (new FileInfo($"assets/voice/{line}.wav").Length - 44) / 88200f;
    float Since(string key) => now - rested.GetValueOrDefault(key, Never);
    /// Urgency 0 fills silence and 1 reacts, but only when the line is fresh and fits. 2 is said next. 3 is a milestone, which lets him finish a word. 4 interrupts.
    void Say(int urgency, params ReadOnlySpan<string> options)
    {
        if (screen != Screen.Play && screen != Screen.Results) return;
        if (urgency < 2 && (quiet > 0 || speaking != null || queued != null)) return;
        // His plain voice wins three times out of four in ordinary moments. Otherwise the take that rested longest is next.
        bool plain = urgency < 2 && rand.NextSingle() < .75f; string pick = null; float best = float.MinValue;
        foreach (string o in options)
        {
            bool fresh = Since(o) > (urgency == 0 ? 11 : 6) && Since("/" + lines[o].Family) > lines[o].Rest;
            if (urgency < 2 && (!fresh || Length(o) > Room(urgency))) continue;
            if (urgency == 2 && Since("/" + lines[o].Family) < 2.5f) continue;
            float score = Math.Min(60, Since(o)) + (fresh ? 200 : 0) + (plain && !char.IsDigit(o[^1]) ? 100 : 0) + rand.NextSingle();
            if (score > best) { best = score; pick = o; }
        }
        if (pick == null) return;
        if (speaking == null) { if (queued == null || urgency >= rank) { queued = null; Speak(pick); } return; }
        if (queued != null && urgency < rank) return;
        queued = pick; rank = urgency; queueT = 1.6f; patience = urgency switch { 2 => 9, 3 => speaking is "start" or "bounce" ? 1 : .5f, _ => 0 }; // His two best sentences are always finished.
    }
    /// Says a line after a pause, for a remark that should not step on the moment.
    void Later(float seconds, int urgency, params string[] options) { later = options; laterT = seconds; laterRank = urgency; }
    float Eta(float x) { float d = (x - sim.x) * Sign(sim.vx); return Abs(sim.vx) < 60 || d < 0 ? 99 : d / Abs(sim.vx); }
    /// Seconds he can talk before a checkpoint, the finish or a spring needs him.
    float Room(int urgency)
    {
        var l = sim.L; float room = 99;
        if (sim.checkpoint + 1 < l.Flags.Count) room = Eta(l.Flags[sim.checkpoint + 1].X);
        if (l.Boss == 0) room = Min(room, Eta(l.Finish));
        room += .3f;
        if (urgency == 0 && Since("/bounce") > lines["bounce"].Rest) foreach (var (sx, sy) in l.Springs) if (Abs(sy - sim.y) < 260 && Eta(sx) is > 1.1f and < 4) room = Min(room, Eta(sx) - 1.7f);
        return room;
    }
    void Speak(string line)
    {
#if RECORD
        if (tap != null) Console.WriteLine($"{tapped / 44100.0,6:F2}  {line,-7} {lines[line].Caption}");
#endif
        rested[line] = rested["/" + lines[line].Family] = now; spoken++; speaking = line; speakT = Length(line); fade = 0;
        if (audio && !mute && set.Voice > 0) { var v = voice[line]; SetSoundVolume(v, set.Voice); SetSoundPitch(v, 1); PlaySound(v); }
        caption = lines[line].Caption; captionAge = 0; captionT = speakT + .7f;
    }
    void Narrate(float dt)
    {
        quiet -= dt; captionT -= dt; captionAge += dt; speakT -= dt; queueT -= dt; duckHold -= dt;
        if (speaking != null)
        {
            duckHold = .14f; bool cut = false;
            if (queued != null && speakT > 0 && (patience -= dt) <= 0)
            {
                // A short fade instead of a chop.
                if (fade <= 0) fade = Cut;
                fade -= dt; cut = fade <= 0; if (audio) SetSoundVolume(voice[speaking], set.Voice * Math.Clamp(fade / Cut, 0, 1));
            }
            if (cut || speakT <= 0)
            {
                if (cut) { clipped++; if (audio) StopSound(voice[speaking]); }
                speaking = null; quiet = queued != null ? cut ? 0 : .1f : .55f;
            }
        }
        if (speaking == null && queued != null && quiet <= 0) { string q = queued; queued = null; if (queueT > 0) Speak(q); }
        if (later.Length > 0 && (laterT -= dt) <= 0) { var o = later; later = []; Say(laterRank, o); }
        if (screen != Screen.Play || !sim.started || sim.won || sim.dead > 0) return;
        var l = sim.L; float x = sim.x, y = sim.y; int dir = sim.vx >= 0 ? 1 : -1; float Ahead(float px) => (px - x) * dir;
        // Praise a whole run of coins, not every coin.
        if (coinRun > 0 && (coinRest -= dt) <= 0) { if (coinRun >= 6 && l.World == 2) Say(1, "clean", "clean2"); if (coinRun >= 6) Say(1, "nice", "love", "nice2"); coinRun = 0; }
        if (quiet > 0 || speaking != null || queued != null) return;
        // Look ahead and call out what is coming. The best line gets the first chance.
        foreach (var (sx, sy) in l.Springs) if (Abs(sy - y) < 260 && Eta(sx) is > 1.1f and < 1.8f) Say(1, "bounce");
        // As in the clip, a slab counts as a block too, unless a real spring is coming up.
        if (!l.Springs.Exists(s => Eta(s.X) < 16)) foreach (var p in l.Plats) if (p.Style is 1 or 5 && Abs(p.Y - y) < 200 && Eta(p.X) is > .5f and < 1.5f) Say(1, "bounce");
        if (sim.ride >= 0 && l.Plats[sim.ride].Kind is PlatKind.MoveH or PlatKind.MoveV) Say(1, "ride");
        for (int i = 0; i < l.Foes.Count; i++)
        {
            if (sim.gone[i]) continue; var (fx, fy) = sim.FoePos(i, sim.clock);
            if (Ahead(fx) is > 300 and < 620 && Abs(fy - y) < 190) { if (l.Foes[i].Kind == FoeKind.Cannon) Say(0, "whoa"); else Say(0, "watch"); }
        }
        foreach (int v in l.Vents) if (Ahead(v) is > 260 and < 560 && sim.Jet(v) > 0) Say(0, "whoa");
        foreach (var z in l.Lasers) if (Ahead(z.X) is > 200 and < 560 && sim.LaserState(z.X) > 0 && y > z.Top) Say(0, "whoa");
        int coins = 0; for (int i = 0; i < l.Items.Count; i++) if (!sim.taken[i] && l.Items[i].Kind is ItemKind.Coin or ItemKind.Star && Ahead(l.Items[i].X) is > 120 and < 760 && Abs(l.Items[i].Y - y) < 220) coins++;
        if (coins >= 4) Say(0, "coins", "coins2");
        if (sim.vy < -900 && !Fighting) Say(0, "up", "up2");
        if (sim.vy > 1150 && !sim.slam) Say(0, "whoa");
        if (l.Classic && x is > 92 * 48 and < 100 * 48) Say(0, "clean");
        if (sim.combo >= 8 && quiet < -.8f) Say(0, "nice", "love", "nice2", "love2");
        if (sim.rush > 0 || l.ChaseFrom < x && x < l.ChaseTo && sim.chaseX > x - 700) Say(0, "move", "move2");
    }
    bool Fighting => sim.L.Boss > 0 && sim.bossHp > 0 && sim.bossState != Sim.Boss.Asleep;
    int clipped;
}
