using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer
{
    // The hardware exposes scanlines 16 through 239. World positions keep
    // their original coordinates so the crop never affects collisions.
    public const int VisibleHeight = Game.Height - 16;

    public void Present(Texture2D canvas, Rectangle view) =>
        DrawTexturePro(canvas, new(0, 0, Game.Width, -VisibleHeight), view, Vector2.Zero, 0, White);

    public void Draw(Game game)
    {
        ClearBackground(Color.Black);
        if (game.Scene is Scene.Title or Scene.Select or Scene.Story)
        {
            FrontScreen(game);
            return;
        }
        if (game.Scene is Scene.Won or Scene.Lost)
        {
            if (game.Scene == Scene.Won) EndingScreen(game);
            else Results(game);
            return;
        }
        int t = game.Descending ? game.DescentTick : game.Tick;
        if (game.ExtendTick >= Game.ExtendStart)
        {
            ExtendScreen(game);
            return;
        }
        if (game.WarpScroll)
        {
            int board = game.WarpBoard;
            if (game.WarpOffset == 0) Board(game.Rooms[board]);
            else ScrollingBoards(game.Rooms[board], game.Rooms[board + 1], game.WarpOffset);
            DrawRectangle(0, 16, Game.Width, 16, Color.Black);
            ScoreStrip(game);
            Hud(game);
            return;
        }
        if (game.Descending)
        {
            ScrollingBoards(game.Rooms[game.Round - 1], game.Room, game.Scroll);
            DrawRectangle(0, 16, Game.Width, 16, Color.Black);
        }
        else Board(game.Room, frozen: game.Frozen);
        ScoreStrip(game);
        if (game.BombAge >= 0) Explosion(game.Room.PowerX, game.Room.PowerY, game.BombAge);
        foreach (var p in game.Drops) DrawPickup(p);
        int enemyTick = game.Descending ? t : game.EnemyTick;
        foreach (var e in game.Enemies)
        {
            if (e.Captive || e.Wait > 0) continue;
            int frame = e.WindingUp ? 0 : (enemyTick / (e.Furious ? 4 : 6) + e.Entry.Delay) % 4;
            int tile = e.Entry.Kind switch
            {
                Species.Banebou => e.Motion == Motion.Leaping ? 0xb98 + 4 * (frame % 3) : 0xba4,
                Species.Monsta => (e.Furious ? 0x14d4 : 0x14cc) + 4 * (frame % 2),
                Species.Pulpul => 0xb68 + 4 * frame,
                Species.Mighta => (e.Aim > 0 ? 0x1028 : 0x1008) + 16 * (frame % 2),
                Species.Hidegons => 0x1e04 + 4 * frame,
                Species.Drunk => 0x1f04 + 4 * (frame % 3),
                Species.Invader => 0x974 + 4 * (frame % 2),
                _ => 0x964 + 4 * frame
            };
            int palette = e.Entry.Kind == Species.Drunk ? 12 : 7;
            Sprite(tile, e.X, e.Y, e.Furious ? 9 : palette, e.Direction > 0);
        }
        if (!game.Descending) DrawHazards(game);
        foreach (var b in game.Orbs) Bubble(b);
        foreach (var f in game.Effects) DrawEffect(f);
        foreach (var h in game.Heroes)
        {
            if (game.Descending)
            {
                if (h.Active) FloatingHero(h, game);
                continue;
            }
            if (h.Lives == 0 || h.Down is > 0 and < 90 || h.Shield % 8 >= 5) continue;
            int art = HeroFrame(h, t);
            int y = h.Down > 0 ? h.Y - (int)(20 * Math.Sin((186 - h.Down) * Math.PI / 96)) : h.Y;
            Sprite(art, h.X, y, h.Id == 0 ? 7 : 8, h.Facing > 0);
        }
        foreach (var p in game.Bursts)
        {
            int age = t - p.Start;
            if (age >= 18) continue;
            Sprite(0x894 + 4 * (age / 6), p.X, p.Y);
        }
        foreach (var p in game.Notes) Points(p, t - p.Start);
        Hud(game);
    }

    // Base tile codes observed in the player object at 0x4cb8 in the RAM capture.
    static int HeroFrame(Hero h, int t)
    {
        if (h.Down > 0)
        {
            int age = 186 - h.Down;
            return (age < 81 ? 0xa8c : 0xaac) + 4 * (age / 3 % 4);
        }
        if (h.Spit > 0) return h.Spit switch
        {
            >= 11 => 0xa04,
            >= 8 => 0xa08,
            >= 5 => 0xa0c,
            _ => 0xa10
        };
        if (h.Air > 0) return h.Air switch
        {
            <= 11 => 0xa74,
            <= 23 => 0xa78,
            <= 29 => 0xa74,
            _ => 0xa6c
        };
        if (h.Falling > 0) return 0xa6c;
        return h.Moving ? 0xa48 + 4 * (t / 5 % 4) : 0xa44 + 8 * (t / 20 % 2);
    }
}
