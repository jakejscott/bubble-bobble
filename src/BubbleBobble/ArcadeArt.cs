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

    void Board(Arena room, int offset = 0)
    {
        if (room.Map != null)
        {
            for (int row = 4; row <= 29; row++)
            for (int col = 0; col < 32; col++)
            {
                if (room.Map[row][col] != '#') continue;
                int x = col * 8, y = row * 8 + offset;
                if (room.Map[row + 1][col] != '#')
                    DrawRectangle(x + 3, y + 4, 8, 8, Ink(0x302448));
                int code = col is < 2 or >= 30 ? room.Tile - 4 + (col & 1) + (row & 1) * 2 : room.Tile;
                Tiles(code, room.Palette, x, y, 8);
            }
            return;
        }
        foreach (var s in room.Shelves)
        {
            int y = s.Y + offset;
            DrawRectangle(s.X, y + 6, s.Width, 4, Ink(0x271341));
            Tiles(room.Tile, room.Palette, s.X, y, s.Width);
            DrawRectangle(s.X, y, s.Width, 1, Ink(0xffffff, 118));
            if (s.Y == 232) Tiles(room.Tile, room.Palette, s.X, 24 + offset, s.Width);
        }
        for (int y = 24; y < 240; y += 8)
        {
            Tiles(room.Tile, room.Palette, 0, y + offset, 16);
            Tiles(room.Tile, room.Palette, 240, y + offset, 16);
        }
        DrawRectangle(0, 24 + offset, 8, 216, Ink(0x170329, 110));
        DrawRectangle(248, 24 + offset, 8, 216, Ink(0x170329, 110));
    }

    void ScrollingBoards(Game game)
    {
        var previous = game.Rooms[game.Round - 1];
        int offset = -game.Scroll;
        Board(previous, offset);
        // Extend the floor and ceiling across the space between playfields.
        for (int y = Game.Height; y < Game.RoomStride + 24; y += 8)
        {
            var room = y < Game.RoomStride ? previous : game.Room;
            Tiles(room.Tile, room.Palette, 0, y + offset, Game.Width);
        }
        Board(game.Room, offset + Game.RoomStride);
    }

    void FloatingHero(Hero h, Game game)
    {
        int palette = h.Id == 0 ? 7 : 8;
        if (game.ReleaseAge >= 10)
        {
            Sprite(0xa6c, h.X, h.Y, palette, h.Id == 0);
            return;
        }

        int code = game.ReleaseAge switch
        {
            >= 4 => 0x1394,
            >= 0 => 0x1374,
            _ => (game.DescentTick / 10) switch
            {
                0 => 0x1304, 1 => 0x130c, 2 => 0x1314, 3 => 0x1334, 4 => 0x133c,
                5 => 0x1344,
                _ => game.DescentTick / 10 % 2 == 0 ? 0x1344 : 0x1364
            }
        };
        // Each 32-pixel frame spans two columns in two separate atlas rows.
        Sprite(code, h.X - 8, h.Y - 8, palette);
        Sprite(code + 4, h.X + 8, h.Y - 8, palette);
        Sprite(code + 24, h.X - 8, h.Y + 8, palette);
        Sprite(code + 28, h.X + 8, h.Y + 8, palette);
    }
}
