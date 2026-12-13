namespace BubbleBobble;

sealed partial class Renderer
{
    void Scores(Game g, bool second, bool blink)
    {
        int firstScore = g.Heroes.Length > 0 ? g.Heroes[0].Score : 0;
        int secondScore = g.Heroes.Length > 1 ? g.Heroes[1].Score : 0;
        if (!blink) Text("1UP", 32, 16, 2, true);
        Text($"{firstScore,7:00}", 8, 24, score: true);
        Text("HIGH SCORE", 88, 16, 1, true);
        Text($"{Math.Max(30000, g.Best),7}", 96, 24, score: true);
        if (second)
        {
            Text("2UP", 200, 16, 5, true);
            Text($"{secondScore,7:00}", 176, 24, score: true);
        }
    }

    void Hud(Game g)
    {
        int t = g.Descending ? g.DescentTick : g.Tick;
        bool previous = g.Descending && g.Scroll < Game.RoomStride;
        int round = g.WarpScroll ? g.WarpBoard + 1 : previous ? g.Round : g.Round + 1;
        int palette = g.Rooms[round - 1].Palette;
        if (g.Frozen) palette = 16 + (palette + 3) % 8;
        void Digit(int code, int x)
        {
            Tiles(code, palette, x, 32, 8);
            Tiles(code + 1, palette, x, 40, 8);
        }
        if (round == 100)
        {
            Digit(0x18a, 0);
            Digit(0x18c, 8);
        }
        else
        {
            if (round >= 10) Digit(0x176 + round / 10 * 2, 0);
            Digit(0x164 + round % 10 * 2, 8);
        }
        Lives(g);
        if (!g.Descending && !g.WarpScroll && !g.Room.Final) WallLetters(g);

        if (g.WarpScroll) return;
        int ready = g.Room.Final ? t - 120 : t;
        if (g.CanJoin && ready is > 0 and <= 336) JoinSign(ready, g.Credits > 0);
        if (g.Warning > 0)
        {
            int y = 128 + Math.Max(0, g.Warning - 74) * 8;
            for (int i = 0; i < 4; i++) Sprite(0x14bc + 4 * i, 104 + i * 16, y);
        }
        else if (!g.Descending && ready is >= 0 and < 90 && g.Clear == 0)
        {
            Text($"ROUND{round,3}", 96, 120);
            Text("READY !", 96, 136);
        }
    }

    void Lives(Game g)
    {
        foreach (var h in g.Heroes)
            for (int i = 0; i < Math.Min(11, h.Lives - 1); i++)
                Tiles(0x90 + h.Id, 7, h.Id == 0 ? i * 8 : 248 - i * 8, 232, 8);
    }

    void WallLetters(Game g)
    {
        foreach (var h in g.Heroes)
        for (int slot = 0; slot < 6; slot++)
        {
            int letter = slot;
            if (h == g.ExtendPlayer)
                letter = (slot + 5 - g.ExtendTick / 5 % 6) % 6;
            else if ((h.Letters & (1 << slot)) == 0) continue;
            Sprite(0x104 + letter * 4, h.Id == 0 ? 8 : 248, 120 + slot * 16, 13);
        }
    }

    void ScoreStrip(Game g)
    {
        Scores(g, g.Heroes.Length == 2, false);
        if (g.Heroes.Length == 1 && (g.Boss == null || g.Boss.Intro == 0))
        {
            bool alternate = (g.Descending ? g.DescentTick : g.Tick) % 120 >= 60;
            if (g.Credits > 0)
            {
                Text(alternate ? "TO" : "PUSH", alternate ? 208 : 200, 16, 4, true);
                Text(alternate ? "START" : "2P", alternate ? 200 : 208, 24, 4, true);
            }
            else
            {
                Text(alternate ? "TO" : "INSERT", alternate ? 208 : 192, 16, 5, true);
                Text(alternate ? "CONTINUE" : "COIN", alternate ? 184 : 200, 24, 5, true);
            }
        }
    }

    void JoinSign(int t, bool credit)
    {
        if (credit)
        {
            int frame = 0x11dc + t / 40 % 2 * 8;
            Sprite(0x11cc, 208, 208, 8);
            Sprite(0x11d0, 224, 208, 8);
            Sprite(frame, 208, 224, 8);
            Sprite(frame + 4, 224, 224, 8);
            return;
        }
        bool going = t >= 270;
        int x = 216 + Math.Max(0, 64 - t) + Math.Max(0, t - 270);
        bool walking = t < 64 || going;
        int top = walking ? 0x1174 + t / 10 % 2 * 32 :
            t < 74 ? 0x1134 : t < 84 ? 0x113c : 0x1104;
        int bottom = walking ? top + 24 : t < 84 ? top + 24 : 0x117c + t / 40 % 2 * 8;
        for (int i = 0; i < 2; i++)
        {
            int part = going ? 1 - i : i;
            Sprite(top + i * 4, x - 8 + 16 * i, 208, 8);
            Sprite(bottom + part * 4, x - 8 + 16 * i, 224, 8, going);
        }
    }

    void Points(Floater p, int age)
    {
        int palette = p.Player == 0 ? 7 : 8;
        int y = p.Y - age * (p.Large ? 2 : 1);
        if (p.Large)
        {
            int x = Math.Clamp(p.X, 24, 232);
            if (p.Value is 10000 or 20000 or 30000)
            {
                Sprite(0x1904 + p.Value / 10000 * 4, x - 24, y, palette);
                for (int i = 0; i < 3; i++) Sprite(0x1bec + i * 4, x - 8 + i * 16, y, palette);
            }
            else if (p.Value <= 8000)
            {
                Sprite(p.Value switch { 2000 => 0x16cc, 4000 => 0x16d0, _ => 0x16d4 }, x - 8, y, palette);
                Sprite(0x16c4, x + 8, y, palette);
            }
            else
            {
                int code = p.Value switch { 16000 => 0x16d8, 32000 => 0x16e4, 64000 => 0x16ec, _ => 0x16f4 };
                Sprite(code, x - 16, y, palette);
                Sprite(code + 4, x, y, palette);
                Sprite(p.Value >= 100000 ? 0x16fc : 0x16e0, x + 16, y, palette);
            }
            return;
        }
        int art = p.Value switch
        {
            < 1000 => 0xe28 + (p.Value - 100) / 50 * 4,
            1000 => 0xe70,
            _ => 0xe74 + p.Value / 1000 * 4
        };
        Sprite(art, p.X, y, palette);
    }
}
