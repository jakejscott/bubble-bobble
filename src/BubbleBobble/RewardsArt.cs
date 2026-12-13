using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer
{
    // $A5E2–$A7CF builds successively larger squares of 16-pixel sprites.
    void Explosion(int x, int y, int age)
    {
        if (age < 9) return;
        int size = Math.Min(4, (age - 1) / 8);
        int tile = size switch { 1 => 0x1804, 2 => 0x1808, 3 => 0x1818, _ => 0x183c };
        for (int row = 0; row < size; row++)
        for (int col = 0; col < size; col++)
        {
            Sprite(tile, x + col * 16 - (size - 1) * 8, y + row * 16 - (size - 1) * 8);
            tile += 4;
        }
        if (size != 4) return;
        Sprite(0x187c, x, y - 40);
        Sprite(0x1880, x - 40, y);
        Sprite(0x1884, x, y + 40);
        Sprite(0x1888, x + 40, y);
    }

    void DrawPickup(Pickup item)
    {
        if (item.Delay > 0) return;
        if (item.Enemy is { } enemy)
        {
            int tile = 0xc04 + 16 * SpriteIndex(enemy.Kind);
            Sprite(tile + 4 * (enemy.Age / 5 % 4), enemy.X, enemy.Y, 7, enemy.Direction > 0);
        }
        else if (item.Large)
        {
            for (int i = 0; i < 4; i++)
                Sprite(item.Prize.Art + i * 4, item.X - 8 + (i % 2) * 16, item.Y - 8 + (i / 2) * 16, item.Prize.Palette);
        }
        else if (item.Remaining > 90 || item.Remaining % 10 < 6)
            Sprite(item.Prize.Art, item.X, item.Y, item.Prize.Palette);
    }

    static int SpriteIndex(Species kind) => kind switch
    {
        Species.ZenChan => 0, Species.Banebou => 1, Species.Mighta => 2, Species.Hidegons => 3,
        Species.Pulpul => 4, Species.Monsta => 5, Species.Invader => 6, _ => 7
    };

    void Bubble(Orb b)
    {
        if (b.Letter >= 0)
        {
            Sprite(0x104 + 4 * b.Letter, b.X, b.Y, 13);
            return;
        }
        int frame = b.Age / 7 % 3;
        int code = b.Kind switch
        {
            Element.Water => 0x1434 + 4 * frame,
            Element.Fire => 0x1404 + 4 * frame,
            Element.Lightning => 0x1464 + 4 * frame,
            _ => 0x810 + 4 * frame
        };
        if (b.Prisoner is { } e)
        {
            ReadOnlySpan<int> bases = [0x1504,0x1534,0x1564,0x1604,0x1634,0x1664,0x1694,0x1594];
            int baseCode = bases[SpriteIndex(e.Entry.Kind)];
            code = baseCode + 4 * frame;
            if (b.Flashes && b.Age % 12 < 6) code += 0x18;
        }
        else if (b.Flying) code = 0x804 + 4 * Math.Min(3, b.Age / 3);
        if (b.Player == 1) code += b.Prisoner == null ? 0x30 : 0x0c;
        Sprite(code, b.X, b.Y);
    }

    void DrawEffect(Effect f)
    {
        if (f.Kind == Element.Fire)
        {
            int left = Math.Max(f.Surface?.X ?? f.X, f.X - f.Spread);
            int right = Math.Min(f.Surface?.End ?? f.X, f.X + f.Spread);
            for (int x = left; x <= right; x += 9) Sprite(0x1494 + 4 * ((f.Age / 6 + x) % 3), x, f.Y);
        }
        else if (f.Kind == Element.Lightning)
        {
            for (int k = 0; k < 3; k++) Sprite(0x14a0 + 4 * (f.Age / 4 % 3), f.X - k * 9 * f.Direction, f.Y);
        }
        else
        {
            for (int k = 4; k >= 0; k--)
            {
                int x = f.X - (f.Surface != null ? k * f.Direction * 5 : 0);
                int y = f.Y - (f.Surface == null ? k * 5 : 0);
                Sprite(0xedc + 4 * ((f.Age / 4 + k) % 3), x, y);
            }
        }
    }
}
