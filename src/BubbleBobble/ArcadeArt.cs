using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer(Assets assets)
{
    static Color Ink(int rgb, int alpha = 255) => new(rgb >> 16, (rgb >> 8) & 255, rgb & 255, alpha);
    static readonly Color Dark = Ink(0x080922), White = Ink(0xfff9e8), Gold = Ink(0xffdc45),
        Aqua = Ink(0x54edff), Pink = Ink(0xff6397), Green = Ink(0x80ff68);

    // Each 16x16 cell packs four consecutive 8x8 graphics codes.
    void Sprite(int code, int x, int y, int palette = 7, bool flip = false, int scale = 1)
    {
        int slot = code / 4;
        var source = new Rectangle(slot % 64 * 16, slot / 64 * 16, flip ? -16 : 16, 16);
        DrawTexturePro(assets.Atlas(palette), source, new(x - 8 * scale, y - 8 * scale, 16 * scale, 16 * scale),
            Vector2.Zero, 0, Color.White);
    }

    void Tiles(int code, int palette, int x, int y, int width)
    {
        int slot = code / 4;
        var source = new Rectangle(slot % 64 * 16 + (code & 1) * 8, slot / 64 * 16 + (code & 2) * 4, 8, 8);
        var atlas = assets.Atlas(palette);
        for (int i = 0; i < width; i += 8) DrawTextureRec(atlas, source, new(x + i, y), Color.White);
    }

    void Word(string text, int x, int y, Color color, int scale = 1, int clip = 8)
    {
        foreach (char ch in text)
        {
            int i = ch is >= 'A' and <= 'Z' ? ch - 'A' : ch is >= '0' and <= '9' ? ch - '0' + 26 : -1;
            if (i >= 0)
                DrawTexturePro(assets.Letters, new(i * 8, 0, 8, clip), new(x, y, 8 * scale, clip * scale),
                    Vector2.Zero, 0, color);
            x += 8 * scale;
        }
    }

    void Center(string text, int y, Color color, int scale = 1) =>
        Word(text, 128 - 4 * scale * text.Length, y, color, scale);

    void Small(string text, int x, int y, Color color) =>
        DrawTextEx(assets.Small, text, new(x, y), 8, 0, color);

    void Caption(string text, int y, Color color) =>
        Small(text, 128 - (int)MeasureTextEx(assets.Small, text, 8, 0).X / 2, y, color);

    static void Star(int x, int y, Color color)
    {
        DrawRectangle(x, y - 2, 1, 5, color);
        DrawRectangle(x - 2, y, 5, 1, color);
    }

    static void Sky(int t, bool title)
    {
        DrawRectangleGradientV(0, 0, 256, 240, Ink(0x020315), Ink(title ? 0x35125c : 0x120a2f));
        for (int i = 0; i < 92; i++)
        {
            int x = (i * 89 + i * i * 7) % 256, y = (i * 61 + 17) % 240;
            int a = (int)(90 + 60 * Math.Sin(t / 25f + i));
            if (title && i % 11 == 0) Star(x, y, Ink(0x92edff, a));
            else DrawPixel(x, y, Ink(0x859aff, title ? a : a / 2));
        }
    }

    void Board(Arena room)
    {
        foreach (var s in room.Shelves)
        {
            DrawRectangle(s.X, s.Y + 6, s.Width, 4, Ink(0x271341));
            Tiles(room.Tile, room.Palette, s.X, s.Y, s.Width);
            DrawRectangle(s.X, s.Y, s.Width, 1, Ink(0xffffff, 118));
            if (s.Y == 232) Tiles(room.Tile, room.Palette, s.X, 24, s.Width);
        }
        for (int y = 24; y < 240; y += 8)
        {
            Tiles(room.Tile, room.Palette, 0, y, 16);
            Tiles(room.Tile, room.Palette, 240, y, 16);
        }
        DrawRectangle(0, 24, 8, 216, Ink(0x170329, 110));
        DrawRectangle(248, 24, 8, 216, Ink(0x170329, 110));
    }
}
