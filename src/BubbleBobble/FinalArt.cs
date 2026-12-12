using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer
{
    void DrawHazards(Game game)
    {
        foreach (var shot in game.Shots)
        {
            int frame = shot.Age / 4 % 3;
            switch (shot.Kind)
            {
                case Missile.Beam:
                    DrawRectangle(shot.X - 1, shot.Y - 6, 3, 12, Pink);
                    DrawRectangle(shot.X, shot.Y - 5, 1, 10, White);
                    break;
                case Missile.Flame:
                    Sprite(0x1e4c + frame * 4, shot.X, shot.Y);
                    break;
                case Missile.Rock:
                    Sprite(0x1004, shot.X, shot.Y);
                    break;
                default:
                    Sprite(0x1f40 + shot.Age / 5 % 4 * 4, shot.X, shot.Y, 12);
                    break;
            }
        }
        foreach (var b in game.Barons)
        {
            if (!b.Dangerous && b.Age % 6 >= 3) continue;
            Sprite(0x14e4 + b.Age / 8 % 2 * 4, b.X, b.Y, 7, b.Facing > 0);
        }
        if (game.Boss is not { } boss) return;
        int sway = (int)(8 * Math.Sin(game.Tick / 36f));
        Captive(56 + sway, 56);
        Captive(200 - sway, 56);
        for (int i = 0; i < 2; i++)
            if (boss.Potions[i]) Sprite(0xd78, SuperDrunk.PotionX(i), 104, 9);

        if (boss.Intro > 0)
        {
            Caption("Take a potion for lightning", 156, Gold);
            Caption("Pop bubbles facing away", 167, White);
        }
        else if (boss.Trapped > 0)
        {
            DrawCircle(boss.X, boss.Y, 42, Ink(0x339aff, 90));
            DrawCircleLines(boss.X, boss.Y, 42, White);
            DrawCircleLines(boss.X, boss.Y, 41, Aqua);
            Star(boss.X - 26, boss.Y - 29, White);
            Caption("POP THE BUBBLE   " + (boss.Trapped + 59) / 60, 43, Gold);
        }

        int start = (boss.DY > 0 ? 0x2080 : 0x2000) + game.Tick / 5 % 2 * 64;
        bool flip = boss.DX > 0;
        int palette = boss.Flash > 0 || boss.Enraged && game.Tick % 12 < 6 ? 9 : 12;
        for (int row = 0; row < 4; row++)
        for (int col = 0; col < 4; col++)
        {
            int code = start + row * 16 + (flip ? 3 - col : col) * 4;
            Sprite(code, boss.X - 24 + 16 * col, boss.Y - 24 + 16 * row, palette, flip);
        }
    }

    void Captive(int x, int y)
    {
        Sprite(0x1b04, x - 8, y - 8, 6);
        Sprite(0x1b08, x + 8, y - 8, 6);
        Sprite(0x1b84, x - 8, y + 8, 6);
        Sprite(0x1b88, x + 8, y + 8, 6);
    }

    int? endingStart;

    void EndingScreen(Game game, int clock)
    {
        endingStart ??= clock;
        int age = clock - endingStart.Value;
        Sky(clock, true);
        bool solo = game.Outcome == Ending.Solo;
        bool reunion = game.Outcome == Ending.Reunion;
        int bob = (int)(3 * Math.Sin(clock / 10f));
        Center("ROUND 100 CLEAR", 18, Aqua);
        Center(solo ? "ONE MORE" : reunion ? "REUNITED" : "TOGETHER", 38, Gold, 2);
        int id = game.Heroes.First(h => h.Lives > 0).Id;
        if (solo)
        {
            Sprite(0xa44, 128, 86 + bob, id == 0 ? 7 : 8, true, 2);
            Captive(76, 80 - bob);
            Captive(180, 80 + bob);
        }
        else
        {
            int walk = Math.Min(34, age / 2);
            Sprite(0xa44, 52 + walk, 86 + bob, 7, true, 2);
            Sprite(0xa44, 204 - walk, 86 - bob, 8, false, 2);
            if (age < 68)
            {
                Captive(112, 80 + bob);
                Captive(144, 80 - bob);
            }
            else
            {
                Sprite(0x1bc4, 113, 94, 6, true);
                Sprite(0x1bc4, 143, 94, 6);
                Sprite(0x1ea4, 128, 69 + bob, 7);
            }
        }
        if (reunion && age >= 80)
        {
            int arrive = Math.Min(45, age - 80);
            Sprite(0xa44, arrive, 78, 7, true, 3);
            Sprite(0xa44, 256 - arrive, 78, 8, false, 3);
        }
        for (int i = 0; i < 16; i++)
            Star(13 + 15 * i, 61 + (i * 17 + clock / 4) % 42, i % 2 == 0 ? Pink : Gold);
        Tiles(0x204, 21, 0, 105, 256);
        Caption(solo ? "The curse still holds." : reunion ? "The spell is broken." : "The girls are safe!", 124, White);
        Caption(solo ? "Finish with both players." : reunion ? "Your family is together again." :
            "Try Super mode together.", 137, Green);
        foreach (var h in game.Heroes)
            Center($"P{h.Id + 1}  {h.Score:0000000}", 153 + h.Id * 13, h.Id == 0 ? Green : Aqua);
        Button(Replay, "PLAY AGAIN", true);
        Caption("ESC   Title screen", 209, Aqua);
    }
}
