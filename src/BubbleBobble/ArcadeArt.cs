using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer(Assets assets)
{
    static readonly Color White = Color.White, Pink = new(255, 0, 119, 255), Aqua = new(0, 187, 255, 255);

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

    // Text objects use transparent ASCII tiles. The score strip has its own
    // opaque alphabet, with digits placed immediately after Z.
    void Text(string text, int x, int y, int palette = 0, bool score = false)
    {
        foreach (char ch in text)
        {
            int code = score ? ch switch
            {
                ' ' => 0x60,
                >= '0' and <= '9' => 0x7b + ch - '0',
                _ => ch + 32
            } : ch;
            Tiles(code, palette, x, y, 8);
            x += 8;
        }
    }

    void Board(Arena room, int offset = 0)
    {
        if (room.Map != null)
        {
            for (int row = 4; row <= 29; row++)
            for (int col = 0; col < 32; col++)
            {
                int code;
                if (room.Map[row][col] == '#')
                    code = col is < 2 or >= 30 ? room.Tile - 4 + (col & 1) + (row & 1) * 2 : room.Tile;
                else
                {
                    // Original shadow tiles join at inside and outside corners.
                    bool left = col > 0 && room.Map[row][col - 1] == '#';
                    bool above = room.Map[row - 1][col] == '#';
                    bool corner = col > 0 && room.Map[row - 1][col - 1] == '#';
                    code = (left, above, corner) switch
                    {
                        (true, true, _) => 0xf0,
                        (true, false, false) => 0xf1,
                        (false, true, true) => 0xf2,
                        (false, false, true) => 0xf3,
                        (true, false, true) => 0xf4,
                        (false, true, false) => 0xf5,
                        _ => 0
                    };
                }
                if (code != 0) Tiles(code, room.Palette, col * 8, row * 8 + offset, 8);
            }
            return;
        }
        foreach (var s in room.Shelves)
        {
            int y = s.Y + offset;
            Tiles(room.Tile, room.Palette, s.X, y, s.Width);
            if (s.Y == 232) Tiles(room.Tile, room.Palette, s.X, 24 + offset, s.Width);
        }
        for (int y = 24; y < 240; y += 8)
        {
            Tiles(room.Tile, room.Palette, 0, y + offset, 16);
            Tiles(room.Tile, room.Palette, 240, y + offset, 16);
        }
    }

    void ScrollingBoards(Game game)
    {
        var previous = game.Rooms[game.Round - 1];
        int offset = -game.Scroll;
        Board(previous, offset);
        // Extend the floor and ceiling across the space between playfields.
        for (int y = Game.Height; y < Game.RoomStride + (game.Room.Map == null ? 24 : 32); y += 8)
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
        BubbleHero(code, h.X, h.Y, palette);
    }

    void BubbleHero(int code, int x, int y, int palette)
    {
        // Each 32-pixel frame spans two columns in two separate atlas rows.
        Sprite(code, x - 8, y - 8, palette);
        Sprite(code + 4, x + 8, y - 8, palette);
        Sprite(code + 24, x - 8, y + 8, palette);
        Sprite(code + 28, x + 8, y + 8, palette);
    }
}
