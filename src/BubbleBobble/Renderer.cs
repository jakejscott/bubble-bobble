using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed partial class Renderer
{
    public static readonly Rectangle Play = new(52, 154, 152, 20);
    public static readonly Rectangle Coop = new(52, 178, 152, 18);
    public static readonly Rectangle Mode = new(52, 142, 152, 12);
    public static readonly Rectangle Replay = new(52, 187, 152, 20);

    public void Present(Texture2D canvas, Rectangle view)
    {
        BeginShaderMode(assets.Screen);
        DrawTexturePro(canvas, new(0, 0, 256, -240), view, Vector2.Zero, 0, Color.White);
        EndShaderMode();
    }

    public void Draw(Game game, int clock, int selected, Campaign campaign = Campaign.Arcade)
    {
        ClearBackground(Dark);
        if (game.Scene != Scene.Won) endingStart = null;
        if (game.Scene == Scene.Title)
        {
            Title(clock, selected, game.Best, campaign);
            return;
        }
        if (game.Scene == Scene.Won && game.Room.Final)
        {
            EndingScreen(game, clock);
            return;
        }
        int t = game.Descending ? game.DescentTick : game.Tick;
        Sky(t, false);
        if (game.Descending) ScrollingBoards(game);
        else Board(game.Room);
        foreach (var p in game.Drops) DrawPickup(p);
        foreach (var e in game.Enemies)
        {
            if (e.Captive || e.Wait > 0) continue;
            int frame = e.WindingUp ? 0 : (t / (e.Furious ? 4 : 6) + e.Entry.Delay) % 4;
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
            if (e.Aim > 0 && t % 6 < 3) Star(e.X + e.Direction * 7, e.Y - 7, Gold);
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
            for (int d = -1; d <= 1; d += 2)
                Star(p.X + d * (5 + age), p.Y - age / 2, age % 4 < 2 ? White : Aqua);
        }
        foreach (var p in game.Notes)
        {
            int age = t - p.Start;
            int w = (int)MeasureTextEx(assets.Small, p.Label, 8, 0).X;
            int x = Math.Clamp(p.X - w / 2, 16, 240 - w);
            int y = Math.Max(33, p.Y - 10 - age / 3);
            DrawRectangle(x - 1, y - 1, w + 2, 10, Ink(0x06051b, 205));
            Small(p.Label, x, y, Gold);
        }
        Hud(game);
        if (game.Warning > 0) Banner("HURRY UP", Pink);
        else if (game.Room.Final && game.Clear > 0) Banner("VICTORY", Aqua);
        else if (game.Clear > 0)
        {
            if (game.Clear > 360) Banner("ROOM CLEAR", Gold);
            else if (game.Clear < 90 && game.Round == game.Rooms.Length - 1) Banner("VICTORY", Aqua);
            else Caption("Collect fruit   " + (game.Clear + 59) / 60, 34, Gold);
        }
        else if (!game.Descending && t < 70) Banner(game.Room.Name, White);
        if (game.Scene != Scene.Playing) Overlay(game);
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

    void Hud(Game g)
    {
        DrawRectangle(0, 0, 256, 24, Ink(0x06051b));
        foreach (var h in g.Heroes)
        {
            int x = h.Id == 0 ? 5 : 175;
            var accent = h.Id == 0 ? Green : Aqua;
            Word($"{h.Id + 1}P", x, 3, accent);
            Word($"{h.Score:0000000}", x + 18, 3, White);
            Sprite(0xa44, x + 7, 16, h.Id == 0 ? 7 : 8, true);
            Word(h.Lives.ToString(), x + 16, 14, accent);
            int icon = x + 38;
            foreach (var prize in Prizes.Upgrades)
            {
                if (!h.Powered(prize.Power)) continue;
                int slot = prize.Art / 4;
                DrawTexturePro(assets.Atlas(prize.Palette), new(slot % 64 * 16, slot / 64 * 16, 16, 16),
                    new(icon - 5, 12, 11, 11), Vector2.Zero, 0, Color.White);
                icon += 11;
            }
        }
        Center("ROOM " + (g.Round + 1).ToString("00"), 3, Gold);
        Center(g.Clear > 0 ? "CLEARED" : g.Boss is { } b ? $"BOSS {SuperDrunk.Health - b.Hits}" : "LEFT " + g.Enemies.Count, 14, Pink);
        if (g.Heroes.Length == 1)
        {
            Word("BEST", 187, 3, Pink);
            Word($"{g.Best:0000000}", 187, 14, White);
        }
    }

    void Banner(string text, Color color)
    {
        int width = text.Length * 8 + 22;
        DrawRectangle(128 - width / 2, 106, width, 22, Ink(0x06051b, 240));
        DrawRectangleLines(128 - width / 2, 106, width, 22, color);
        Center(text, 114, color);
    }

    void Logo(string text, int y, Color top, Color bottom, Color edge)
    {
        for (int i = 0; i < text.Length; i++)
        {
            string c = text[i].ToString();
            int x = 32 + i * 32;
            int dy = y + (int)(Math.Abs(i - 2.5f) * 2);
            for (int d = 6; d >= 0; d--)
            {
                Word(c, x - 2, dy + d, Dark, 4);
                Word(c, x + 2, dy + d, Dark, 4);
                Word(c, x, dy + d + 2, Dark, 4);
            }
            for (int d = 5; d > 0; d--) Word(c, x, dy + d, edge, 4);
            Word(c, x, dy, bottom, 4);
            Word(c, x, dy, top, 4, 4);
            Word(c, x, dy, White, 4, 1);
        }
    }

    void Title(int t, int selected, int best, Campaign campaign)
    {
        Sky(t, true);
        for (int i = 0; i < 12; i++)
        {
            int x = i % 2 == 0 ? 12 + (i * 7) % 18 : 244 - (i * 7) % 18;
            int y = 226 - (i * 53 + t / 3) % 208;
            Sprite(0x804 + 4 * (i % 5) + 0x30 * (i % 2), x, y);
        }
        Tiles(0x2ac, 18, 0, 0, 256);
        Tiles(0x2ac, 18, 0, 232, 256);
        Center($"BEST {best:0000000}", 14, Gold);
        Logo("BUBBLE", 26, Ink(0x94ffff), Ink(0x18d6ff), Ink(0x304cb9));
        Logo("BOBBLE", 63, Ink(0xffef90), Ink(0xffae30), Ink(0xd73950));
        Star(29, 42, Aqua);
        Star(228, 81, Gold);
        Tiles(0x204, 21, 40, 137, 176);
        int idle = 0xa44 + 8 * (t / 20 % 2);
        Sprite(idle, 64, 121, 7, true, 2);
        Sprite(idle, 192, 121, 8, false, 2);
        int bob = (int)(Math.Sin(t / 16f) * 3);
        Sprite(0x1504 + 4 * (t / 7 % 3), 128, 118 + bob, 7, false, 2);
        Sprite(0x80c, 99, 122 - bob);
        Sprite(0x83c, 157, 122 - bob);
        Caption(campaign switch
        {
            Campaign.Super => "< SUPER   100 ROUNDS >",
            Campaign.Remix => "< REMIX   12 ROOMS >",
            _ => "< ARCADE   100 ROUNDS >"
        }, 145, Gold);
        Button(Play, "1 PLAYER", selected == 0);
        Button(Coop, "2 PLAYERS", selected == 1);
        Caption(selected == 0 ? "ARROWS  Move / jump    SPACE  Blow" : "P1  Arrows + Space    P2  WASD + F", 202, White);
        Caption("Hold jump to bounce on bubbles", 212, Aqua);
        Caption(assets.Muted ? "ENTER Start   P Pause   M Unmute" : "ENTER Start   P Pause   M Mute", 222, Ink(0xc3b8ec));
    }

    void Button(Rectangle r, string label, bool active)
    {
        DrawRectangleRec(r, active ? Gold : Dark);
        DrawRectangleLines((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height, active ? White : Ink(0x7167a7));
        Center(label, (int)(r.Y + r.Height / 2 - 3), active ? Dark : White);
        if (active)
        {
            Sprite(0xc84, 65, (int)(r.Y + r.Height / 2), 9);
            Sprite(0xc84, 191, (int)(r.Y + r.Height / 2), 9);
        }
    }

    void Overlay(Game g)
    {
        bool paused = g.Scene == Scene.Paused;
        DrawRectangle(0, 0, 256, 240, Ink(0x06021c, 166));
        DrawRectangle(16, 45, 224, 155, Dark);
        DrawRectangleLines(18, 47, 220, 151, Aqua);
        Center(g.Room.Name, 59, Aqua);
        Center(paused ? "PAUSED" : g.Scene == Scene.Lost ? "GAME OVER" : "YOU WIN", 78, Gold, 2);
        if (paused)
        {
            Caption("P1  Arrows to move and jump", 106, White);
            Caption("SPACE  Blow     Hold UP  Bounce", 118, Green);
            Caption(g.Heroes.Length == 2 ? "P2  WASD + F" : "A D  Move    W  Jump    J  Blow", 130, White);
        }
        else
        {
            foreach (var h in g.Heroes) Center($"P{h.Id + 1}  {h.Score:0000000}", 108 + 15 * h.Id, h.Id == 0 ? Green : Aqua);
        }
        Button(Play, paused ? "RESUME" : "PLAY AGAIN", true);
        Caption("ESC  Title screen", 181, White);
    }
}
