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
                    if (shot.Impact == 0) Sprite(0xec4 + (shot.Age + 1) / 3 % 2 * 4, shot.X, shot.Y);
                    else if ((shot.Impact - 1) % 10 < 4) Sprite(0xecc, shot.X, shot.Y);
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

        if (boss.Trapped > 0)
        {
            DrawCircle(boss.X, boss.Y, 42, new Color(51, 154, 255, 90));
            DrawCircleLines(boss.X, boss.Y, 42, White);
            DrawCircleLines(boss.X, boss.Y, 41, Aqua);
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
}
