using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer
{
    void Bubble(Orb b)
    {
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
            int baseCode = e.Entry.Kind switch
            {
                Species.Walker => 0x1504,
                Species.Hopper => 0x1534,
                _ => 0x1564
            };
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
