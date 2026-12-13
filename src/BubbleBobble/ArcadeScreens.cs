using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer
{
    // These six values are cycled through colour 14 of the logo palette.
    static readonly Color[] LogoColors =
    [
        new(255,0,119,255), new(255,102,119,255), new(255,119,85,255),
        new(255,136,0,255), new(255,170,0,255), new(255,255,0,255)
    ];

    void FrontScreen(Game g)
    {
        int t = g.UiTick;
        if (g.Scene == Scene.Story)
        {
            Story(t);
            return;
        }
        bool select = g.Scene == Scene.Select;
        Scores(g, true, !select && t % 60 >= 48);
        if (select)
        {
            Text("SELECT GAME MODE", 64, 72);
            DrawTextureRec(assets.Modes, new(0, g.Campaign == Campaign.Super ? 32 : 0, 192, 32), new(32, 112), White);
            Text("PUSH", 112, 168, t % 30 < 15 ? 0 : 1);
            Tiles(0x27c2, 7, 120, 176, 8);
            Tiles(0x27c3, 7, 128, 176, 8);
            Tiles(0x27c9, 7, 120, 184, 8);
            Tiles(0x27ca, 7, 128, 184, 8);
            return;
        }

        Text($"CREDIT{g.Credits,3}", 176, 232);
        if (g.Credits == 0)
        {
            if (t % 480 >= 390)
            {
                Text("INSERT COIN", 88, 120);
                return;
            }
            DrawTextureRec(assets.Logo, new(0, 0, 176, 144), new(40, 32), White);
            DrawTextureRec(assets.Logo, new(0, 144, 176, 144), new(40, 32), LogoColors[t / 2 % 6]);
        }
        else
        {
            Text("PUSH", 112, 64);
            Text(g.Credits == 1 ? "ONLY 1 PLAYER BUTTON" : "1 OR 2 PLAYER BUTTON", 48, 80);
            Text("1ST BONUS FOR  30000 PTS.", 32, 112);
            Text("2ND BONUS FOR 100000 PTS.", 32, 128);
            Text("AND MYSTERY !?...", 64, 144);
        }

        for (int i = 0; i < 19; i++)
            Tiles(i + 1, 1, 88 + (i % 10 + i / 10) * 8, 176 + (i / 10) * 8, 8);
        Text("@ 1986 TAITO AMERICA CORP.", 24, 200);
        Text("LICENSED TO ROMSTAR FOR U.S.A.", 8, 216);
    }

    void Story(int t)
    {
        int fade = Math.Clamp((420 - t) * 2, 0, 255);
        DrawTexture(assets.Story, 0, 16, new Color(fade, fade, fade, 255));
        Text("NOW,IT IS BEGINNING OF A", 32, 32, 1);
        Text("FANTASTIC STORY!! LET'S MAKE A", 8, 48, 1);
        Text("JOURNEY TO THE CAVE OF MONSTERS!", 0, 64, 1);
        Text("GOOD LUCK!", 88, 80, 1);
        for (int i = 0; i < 24; i++)
        {
            int age = t - i * 9;
            if (age is < 0 or > 208) continue;
            double angle = i * Math.PI / 6;
            int x = 128 + (int)(age * Math.Cos(angle));
            int y = 128 + (int)(age * Math.Sin(angle));
            Sprite(0x8d4 + 4 * Math.Min(5, age / 22), x, y);
        }
        int approach = Math.Clamp(t - 180, 0, 120) / 10;
        int rise = Math.Max(0, t - 430);
        int height = 128 + (int)(8 * Math.Sin(t / 30.0)) - rise;
        int frame = t / 10 % 2 == 0 ? 0x1344 : 0x1364;
        BubbleHero(frame, 53 + approach, height, 7);
        BubbleHero(frame, 203 - approach, height, 8);
    }

    void Results(Game g)
    {
        Scores(g, g.Heroes.Length == 2, false);
        if (g.UiTick >= 280)
        {
            Text("GAME OVER", 96, 128);
            return;
        }

        DrawTexture(assets.Record, 0, 32, White);
        Sprite(0x1bc8, 112, 224, 3, true);
        Sprite(0x1bc8, 144, 224, 6);
        foreach (var h in g.Heroes)
        {
            bool right = h.Id == 1;
            int palette = right ? 8 : 7;
            int y = 55 + g.Round * 16 / 10;
            // The two ticks in the shaft use the record screen's alternate palette.
            void Marker(int top, Color colour)
            {
                int start = right ? 136 : 104;
                DrawRectangle(start, top, 16, 3, new Color(68, 0, 0, 255));
                DrawRectangle(start + 1, top + 1, 14, 1, colour);
            }
            Marker(55 + (g.RecordRound - 1) * 16 / 10 + 1, Pink);
            Marker(y, right ? Aqua : new Color(0, 255, 0, 255));
            BubbleHero(0x1304, right ? 144 : 112, y - 8, palette);
            int x = right ? 230 : 26;
            int dir = right ? -1 : 1;
            Sprite(0x12b4, x - dir * 24, y, palette, right);
            for (int i = 1; i <= 4; i++)
                Sprite(0x12b4 + i * 4, x + dir * (8 + i * 16), y, palette, right);
            Sprite(0x12c8, x - dir * 24, y + 16, palette, right);
            Sprite(0x12cc, x + dir * 24, y + 16, palette, right);
            int n = g.Round + 1;
            // Digits are split into two rows of five 16x32 sprites.
            static int Digit(int value) => value / 5 * 40 + value % 5 * 4;
            int left = n == 100 ? 0x17e0 : 0x1740 + Digit(n / 10);
            int last = n == 100 ? 0x17e4 : 0x1790 + Digit(n % 10);
            int stride = n == 100 ? 8 : 20;
            Sprite(left, x - 8, y, palette);
            Sprite(left + stride, x - 8, y + 16, palette);
            Sprite(last, x + 8, y, palette);
            Sprite(last + stride, x + 8, y + 16, palette);
        }
        Text("TODAY'S RECORD IS", 8, 40);
        if (g.UiTick % 60 < 54) Text($"\"ROUND {g.RecordRound,3}\"", 152, 40, 1);
    }

    void EndingScreen(Game g)
    {
        int t = g.UiTick;
        if (t >= 580) { ResultsAfterEnding(g); return; }
        int bounce = (int)(4 * Math.Sin(t / 14.0));
        switch (g.Outcome)
        {
            case Ending.Solo:
                Text("CONGRATULATIONS!", 64, 40, 1);
                Text("BUT THIS IS NOT A TRUE ENDING!", 8, 64, 4);
                Text("COME HERE WITH YOUR FRIENDS!", 16, 96, 1);
                Text("YOU WILL BE IMPRESSED BY", 32, 128);
                Text("THE TRUTH OF THIS STORY !!", 24, 144);
                Text("NEVER FORGET YOUR", 24, 176);
                Text("FRIEND !", 168, 176, 1);
                Text("TRY AGAIN !!", 80, 208);
                return;
            case Ending.Together:
                Text("CONGRATULATIONS!", 64, 40, 1);
                Text("NOW,YOU FOUND THE MOST", 40, 64, 4);
                Text("IMPORTANT MAGIC IN THE WORLD.", 16, 80, 4);
                Text("IT'S", 24, 112);
                Text("\"LOVE\"", 64, 112, 1);
                Text("&", 120, 112);
                Text("\"FRIENDSHIP\"", 136, 112, 1);
                Text("!", 232, 112);
                break;
            case Ending.Reunion:
                Text("CONGRATULATIONS!", 64, 40, 1);
                Text("YOU COULD HELP YOUR FATHER &", 16, 64);
                Text("MOTHER! THEY WERE CONTROLED", 16, 80);
                Text("BY SOMEONE. WHO IS HE? NO ONE", 16, 96);
                Text("KNOWS OF IT! THE TRUTH IS IN", 16, 112);
                Text("THE DARKNESS FOREVER ....", 16, 128);
                Text("THE END !", 96, 152, 1);
                break;
        }
        int walk = Math.Min(t / 2, 54);
        Sprite(0xa44, 32 + walk, 200 + bounce, 7, true);
        Sprite(0xa44, 224 - walk, 200 - bounce, 8);
        if (t < 108)
        {
            Captive(112, 192 + bounce);
            Captive(144, 192 - bounce);
        }
        else
        {
            Sprite(0x1bc4, 112, 200, 3, true);
            Sprite(0x1bc4, 144, 200, 6);
            Sprite(0x1ea4, 128, 178 + bounce, 7);
        }
    }

    void ResultsAfterEnding(Game g)
    {
        Scores(g, g.Heroes.Length == 2, false);
        Text("GAME OVER", 96, 128);
    }
}
