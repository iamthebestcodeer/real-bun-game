using static System.MathF;

partial class Game
{
    record struct Platform(int X, int Y, int W, int Kind);
    record struct Item(float X, float Y, int Kind);
    readonly List<Platform> floors = [];
    readonly List<Item> items = [];
    readonly List<int> vents = [];
    readonly List<(int X, int Y)> flags = [];
    bool[] used = [];
    const int Finish = 532 * 48;
    // Platform styles: masonry, console, rail, pink hover pad, thin masonry.
    void Course()
    {
        void P(int x, int y, int w, int kind = 0) => floors.Add(new(x * 48, y, w * 48, kind));
        void I(float x, int y, int k = 0) => items.Add(new(x * 48, y, k));
        void Line(int x, int y, int n, int step = 2) { for (int i = 0; i < n; i++) I(x + i * step, y); }
        void Pit(int x) => vents.Add(x * 48);
        void Flag(int x, int y) { flags.Add((48 * x, y)); P(x - 2, y, 8); }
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
        // Moving sentries patrol the two paths above the furnace.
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
        // Alternating climbs and drops with a lower recovery path.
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
        // Final relay. Long jumps alternate with short precision landings.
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
        P(517, 526, 32); Line(519, 454, 6); used = new bool[items.Count];
    }
}
