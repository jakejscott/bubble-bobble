using System.Text.Json;

namespace BubbleBobble;

enum Campaign { Arcade, Super }

sealed record RoundData(int Number, int Palette, int SuperPalette, int BonusX, int BonusY,
    int PowerX, int PowerY, int TrapSeconds, int Speed, int FlowSpeed, int Hurry, int Chase,
    int Lightning, int Water, int Fire, int[] Counts, int Variants, Spawn[] Entries, string[] Map);

static class ArcadeRounds
{
    static readonly RoundData[] Data = Read();
    public static readonly Arena[] Normal = Data.Select(r => new Arena(r, false)).ToArray();
    public static readonly Arena[] Super = Data.Select(r => new Arena(r, true)).ToArray();

    static RoundData[] Read()
    {
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "assets/levels/rounds.json"));
        var rooms = JsonSerializer.Deserialize<RoundData[]>(file);
        if (rooms == null || rooms.Length != 100) throw new InvalidDataException("Expected 100 arcade rounds.");
        return rooms;
    }
}

// Pixel coordinates are sprite centres. A shelf's Y is its top surface.
readonly record struct Shelf(int X, int Y, int Width)
{
    public int End => X + Width;
    public bool Supports(int x, int radius = 7) => x + radius >= X && x - radius < End;
}

enum Species { ZenChan, Banebou, Monsta, Hidegons, Pulpul, Mighta, Invader, Drunk }
enum Element { Plain, Water, Lightning, Fire }
readonly record struct Spawn(int X, int Y, int Delay, int Direction, Species Kind);
enum Wind { Solid, Up, Right, Left, Down }

sealed class Arena
{
    public const int Left = 24, Right = 232, Top = 40, Ground = 224;
    public readonly int Tile, Palette, Speed, FlowSpeed, TrapSeconds;
    public readonly Shelf[] Shelves;
    public readonly Spawn[] Wave;
    public readonly int BonusX, BonusY, PowerX, PowerY;

    public readonly string[] Map;
    public readonly bool Final;
    public readonly int HurryAt, ChaseAt;
    public readonly int Lightning, Water, Fire;

    public Arena(RoundData r, bool super)
    {
        if (r.Map.Length != 32 || r.Map.Any(row => row.Length != 32) ||
            r.Counts.Length != 6 || r.Counts.Sum() != r.Entries.Length)
            throw new InvalidDataException($"Invalid round {r.Number}.");
        Final = r.Number == 100;
        Tile = 0x208 + (r.Number - 1) * 5;
        Palette = super ? r.SuperPalette : r.Palette;
        Map = r.Map;
        (BonusX, BonusY, PowerX, PowerY) = (r.BonusX, r.BonusY, r.PowerX, r.PowerY);
        (Speed, FlowSpeed, TrapSeconds) = (r.Speed, r.FlowSpeed, r.TrapSeconds);
        (Lightning, Water, Fire) = (r.Lightning, r.Water, r.Fire);
        HurryAt = r.Number is 97 or 100 ? int.MaxValue : r.Hurry * 60;
        ChaseAt = HurryAt == int.MaxValue ? int.MaxValue : HurryAt + (r.Chase + 1) * 60;

        // Each exposed horizontal run is a possible landing surface. The full
        // map is retained for side collisions, rendering and bubble currents.
        List<Shelf> shelves = [];
        for (int y = 5; y <= 29; y++)
        {
            bool Floor(int x) => x < 30 && Map[y][x] == '#' && Map[y - 1][x] != '#';
            for (int x = 2; x < 30;)
            {
                if (!Floor(x)) { x++; continue; }
                int start = x++;
                while (Floor(x)) x++;
                shelves.Add(new(start * 8, y * 8, (x - start) * 8));
            }
        }
        Shelves = shelves.ToArray();

        // Super mode rearranges the six count fields before assigning slots.
        int[] counts = (int[])r.Counts.Clone();
        if (super)
        {
            (counts[0], counts[3]) = (counts[3], counts[0]);
            (counts[4], counts[5]) = (counts[5], counts[4]);
        }
        Species[] kinds =
        [
            !super && (r.Variants & 1) != 0 ? Species.Invader : Species.ZenChan,
            Species.Banebou,
            ((r.Variants & 16) != 0) ^ super ? Species.Drunk : Species.Mighta,
            Species.Hidegons, Species.Pulpul, Species.Monsta
        ];
        Wave = Final ? [] : new Spawn[r.Entries.Length];
        int slot = 0;
        for (int k = 0; !Final && k < kinds.Length; k++)
            for (int n = 0; n < counts[k]; n++, slot++)
                Wave[slot] = r.Entries[slot] with { Kind = kinds[k] };
    }

    public bool Supported(int x, int y, int radius = 7)
    {
        foreach (var s in Shelves)
            if (y == s.Y - 8 && s.Supports(x, radius)) return true;
        return false;
    }

    public bool Vent(int x) => OpenAt(x, 32);

    // A bubble samples the current only on crossing a cell boundary.
    public Wind Current(int x, int y) => Cell(x, y) switch
    {
        '#' => Wind.Solid, '>' => Wind.Right, '<' => Wind.Left, 'v' => Wind.Down, _ => Wind.Up
    };

    char Cell(int x, int y) => Map[(y & 255) / 8][Math.Clamp(x, 0, 255) / 8];

    public bool Blocked(int x, int y, int direction)
    {
        if (x + direction is < Left or > Right) return true;
        if (direction == 0) return false;
        int edge = x + direction * 8;
        // Jumping through a ledge must allow the actor to leave it.
        return (Cell(edge, y) == '#' && Cell(edge - direction, y) != '#') ||
               (Cell(edge, y - 8) == '#' && Cell(edge - direction, y - 8) != '#');
    }

    public bool ClearPath(int x, int target, int y)
    {
        int direction = Math.Sign(target - x);
        for (; x != target; x += direction)
            if (Blocked(x, y, direction)) return false;
        return true;
    }

    public bool OpenAt(int x, int y) => Cell(x, y) != '#';

    public bool CanSteer(int x, int y, int direction)
    {
        int edge = x + direction * 8;
        return OpenAt(edge, y) && OpenAt(edge, y - 8) && OpenAt(edge, y + 8);
    }

    public bool CanJumpAcross(int x, int y, int direction, bool descending)
    {
        if (direction < 0 ? x < Left : x >= Right - 1) return false;
        int edge = x + direction * 9;
        bool center = OpenAt(edge, y);
        bool above = OpenAt(edge, y - 8);
        bool below = OpenAt(edge, y + 8);
        return descending ? center && above && below : center || above && below;
    }
}
