namespace BubbleBobble;

// Pixel coordinates are sprite centres. A shelf's Y is its top surface.
readonly record struct Shelf(int X, int Y, int Width)
{
    public int End => X + Width;
    public bool Supports(int x, int radius = 7) => x + radius >= X && x - radius < End;
}

enum Species { ZenChan, Banebou, Monsta, Hidegons, Pulpul, Mighta, Invader, Drunk }
enum Element { Plain, Water, Lightning, Fire }
readonly record struct Spawn(int X, int Y, int Delay, int Direction, Species Kind);
enum Wind { Up, Right, Left, Down }

sealed partial class Arena
{
    public const int Left = 24, Right = 232, Top = 40, Ground = 224;
    public readonly string Name;
    public readonly int Tile, Palette, Speed, FlowSpeed, TrapSeconds, Collector;
    public readonly Element Special;
    public readonly Shelf[] Shelves;
    public readonly Spawn[] Wave;
    public readonly bool Open;
    public readonly int BonusX, BonusY, PowerX, PowerY;

    public Arena(string name, int tile, int palette, int speed, int flow, int seconds, int collector,
        bool open, Element special, string[] rows, Spawn[] wave)
    {
        Name = name;
        (Tile, Palette, Speed, FlowSpeed, TrapSeconds, Collector) = (tile, palette, speed, flow, seconds, collector);
        (Open, Special, Wave) = (open, special, wave);
        var shelves = new List<Shelf>();
        for (int i = 0; i < rows.Length; i++)
        {
            // Each pair is the first tile and the number of tiles in a ledge.
            foreach (var run in rows[i].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var spec = run.Split('+');
                shelves.Add(new(int.Parse(spec[0]) * 8, 72 + i * 40, int.Parse(spec[1]) * 8));
            }
        }
        var perch = shelves.OrderBy(s => Math.Abs(s.Y - 112) + Math.Abs(s.X + s.Width / 2 - collector)).First();
        (BonusX, BonusY) = (perch.X + perch.Width / 2, perch.Y - 8);
        var power = shelves.Where(s => s != perch)
            .OrderBy(s => Math.Abs(s.Y - 152) + Math.Abs(s.X + s.Width / 2 - collector)).First();
        (PowerX, PowerY) = (power.X + power.Width / 2, power.Y - 8);
        if (Open) shelves.AddRange([new(16, 232, 56), new(104, 232, 48), new(184, 232, 56)]);
        else shelves.Add(new(16, 232, 224));
        Shelves = shelves.ToArray();
    }

    public bool Supported(int x, int y, int radius = 7)
    {
        foreach (var s in Shelves)
            if (y == s.Y - 8 && s.Supports(x, radius)) return true;
        return false;
    }

    public bool Vent(int x) => Map != null ? Cell(x, 32) != '#' :
        Open && (Math.Abs(x - 88) <= 8 || Math.Abs(x - 168) <= 8);

    // A bubble samples the current only on crossing a cell boundary.
    public Wind Current(int x, int y)
    {
        if (Map != null) return Cell(x, y) switch
        {
            '>' => Wind.Right, '<' => Wind.Left, 'v' => Wind.Down, _ => Wind.Up
        };
        if (y >= Top + 32 || Vent(x)) return Wind.Up;
        if (x < Collector - 16) return Wind.Right;
        if (x >= Collector + 16) return Wind.Left;
        return y < Top + 24 ? Wind.Down : Wind.Up;
    }
}

static class Rounds
{
    static Spawn Drop(int x, int tier, int delay, int dir, Species kind = Species.ZenChan) =>
        new(x, Arena.Ground - tier * 40, delay, dir, kind);
    const Species H = Species.Banebou, F = Species.Monsta;
    // Original rooms. Tiers count up from the floor, and delay is in ticks.
    public static readonly Arena[] All =
    [
        new("ROSE KEEP",0x204,21,10,4,30,128,false,Element.Plain,
            ["11+10", "2+2 7+18 28+2", "3+7 13+6 22+7", "2+4 10+12 26+4"],
            [Drop(128,3,1,-1),Drop(128,3,21,-1),Drop(128,3,41,-1)]),
        new("SKY STAIRS",0x2AC,18,10,4,30,112,false,Element.Plain,
            ["9+14", "5+8 19+8", "2+6 11+10 24+6", "6+8 18+8"],
            [Drop(96,4,1,1),Drop(160,4,1,-1),Drop(64,3,31,-1),Drop(192,3,31,1,H)]),
        new("TWIN WELLS",0x394,22,10,4,24,128,true,Element.Plain,
            ["3+6 13+6 23+6", "7+6 19+6", "3+5 11+10 24+5", "5+7 20+7"],
            [Drop(48,4,1,1),Drop(208,4,1,-1),Drop(128,2,12,-1,H),Drop(128,2,36,1,H)]),
        new("MOON BRIDGE",0x228,17,11,5,24,144,false,Element.Lightning,
            ["12+8", "2+9 21+9", "6+20", "3+4 11+3 18+3 25+4"],
            [Drop(128,4,1,1,F),Drop(56,3,1,1),Drop(200,3,1,-1),Drop(104,2,25,-1,H),Drop(152,2,25,1,H)]),
        new("TIDE POOLS",0x374,18,11,5,20,128,true,Element.Water,
            ["6+20", "3+8 21+8", "7+6 19+6", "2+4 11+10 26+4"],
            [Drop(96,4,1,-1),Drop(160,4,1,1),Drop(128,4,15,-1,H),Drop(72,2,28,1),Drop(184,2,28,-1)]),
        new("CINDER HALL",0x2E4,16,12,5,20,104,false,Element.Fire,
            ["4+8 20+8", "9+14", "2+6 14+4 24+6", "5+8 19+8"],
            [Drop(48,4,1,1,F),Drop(208,4,1,-1,F),Drop(128,3,10,1),Drop(128,3,30,-1),Drop(128,2,30,1,H)]),
        new("CLOUD RINGS",0x3D0,23,12,6,18,128,true,Element.Lightning,
            ["6+7 19+7", "2+6 11+10 24+6", "7+5 20+5", "3+5 13+6 24+5"],
            [Drop(96,4,1,-1,H),Drop(160,4,1,1,H),Drop(120,3,12,-1),Drop(136,3,12,1),Drop(40,3,32,1,F),Drop(216,3,32,-1,F)]),
        new("JELLY VAULT",0x28C,21,13,6,18,152,true,Element.Water,
            ["11+10", "6+7 19+7", "3+6 14+4 23+6", "7+18"],
            [Drop(128,4,1,-1),Drop(128,4,21,1),Drop(128,4,41,-1),Drop(80,3,1,1,H),Drop(176,3,1,-1,H),Drop(128,2,30,1,F)]),
        new("GLASS GARDEN",0x2CC,22,13,6,16,128,false,Element.Fire,
            ["3+7 12+8 22+7", "7+6 19+6", "3+10 19+10", "5+4 12+8 23+4"],
            [Drop(64,4,1,-1,F),Drop(192,4,1,1,F),Drop(128,4,1,-1,H),Drop(128,4,21,1,H),Drop(96,2,20,1),Drop(160,2,20,-1)]),
        new("STAR CASCADE",0x344,17,14,6,15,128,true,Element.Lightning,
            ["8+16", "4+6 14+4 22+6", "2+4 9+14 26+4", "4+7 21+7"],
            [Drop(128,4,1,-1),Drop(128,4,21,1),Drop(128,4,41,-1,H),Drop(56,3,1,1),Drop(200,3,1,-1),Drop(80,2,30,1,F),Drop(176,2,30,-1,F)]),
        new("GOLDEN GATE",0x3F8,23,14,7,14,120,false,Element.Water,
            ["4+9 19+9", "9+14", "4+7 21+7", "2+4 10+12 26+4"],
            [Drop(64,4,1,1,H),Drop(192,4,1,-1,H),Drop(128,3,1,-1,F),Drop(128,3,36,1,F),Drop(96,3,15,-1),Drop(160,3,15,1),Drop(128,1,49,1,H)]),
        new("CROWN SPIRE",0x3B8,20,15,7,12,128,true,Element.Fire,
            ["2+4 12+8 26+4", "5+7 20+7", "2+6 11+10 24+6", "6+6 20+6"],
            [Drop(128,4,1,-1,F),Drop(128,4,31,1,F),Drop(64,3,1,1,H),Drop(192,3,1,-1,H),Drop(128,2,20,-1),Drop(128,2,40,1),Drop(128,2,60,-1)])
    ];
}
