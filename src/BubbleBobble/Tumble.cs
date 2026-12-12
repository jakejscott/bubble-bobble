namespace BubbleBobble;

// Slots have different launch paths, so a group of defeated enemies fans out.
// Each step moves up to two pixels per axis, stopping at a tile boundary.
sealed class Tumble
{
    readonly record struct Step(int X, int Y);

    // Steep to shallow. B moves on both axes, X and Y on one, . pauses.
    // A negative slope plays the same horizontal pattern on the way down.
    static Step[] Arc(params (int slope, int repeats)[] segments)
    {
        var path = new List<Step>();
        foreach (var (slope, repeats) in segments)
        {
            string pattern = Math.Abs(slope) switch
            {
                0 => "X",
                1 => "BYYYY",
                2 => "BYYBYYBYYX",
                3 => "BYBYX",
                5 => "BBXB.",
                6 => "BXBXXBXBX.",
                7 => "BXXXX",
                8 => "Y",
                _ => throw new ArgumentOutOfRangeException(nameof(segments))
            };
            for (int i = 0; i < repeats; i++)
                foreach (char axis in pattern)
                    path.Add(new(axis is 'B' or 'X' ? 1 : 0, axis is 'B' or 'Y' ? -Math.Sign(slope) : 0));
        }
        return path.ToArray();
    }

    static readonly Step[][] Launch =
    [
        Arc((1,2),(2,1),(3,1),(5,1),(0,2),(-5,1),(-3,1),(-2,1),(-1,2)),
        Arc((2,1),(3,2),(5,2),(0,6),(-5,2),(-3,2),(-2,1),(-1,2),(-8,1)),
        Arc((3,2),(5,1),(6,1),(7,1),(0,6),(-7,1),(-6,1),(-5,1),(-3,2)),
        Arc((2,1),(3,2),(5,2),(6,1),(7,1),(0,3),(-7,1),(-6,1),(-5,2),(-3,2),(-2,1))
    ];

    static readonly Step[][] Rebound =
    [
        Arc((-2,1)),
        Arc((-5,2),(-3,2),(-2,1)),
        Arc((0,6),(-7,2),(-5,2),(-3,2),(-2,1)),
        Arc((0,8),(-7,3),(-5,3),(-3,3),(-2,1)),
        Arc((-7,1),(0,4),(-7,4),(-5,4),(-3,4),(-2,1)),
        Arc((-7,2),(0,4),(-7,5),(-5,5),(-3,5),(-2,1))
    ];

    readonly int slot;
    Step[] path;
    int frame;
    public readonly Species Kind;
    public int X, Y, Direction, Age;

    public Tumble(Monster enemy, int x, int y)
    {
        Kind = enemy.Entry.Kind;
        slot = enemy.Slot;
        path = Launch[slot % Launch.Length];
        X = x;
        Y = y;
        Direction = x < Arena.Left + 8 ? 1 : x >= Arena.Right + 8 ? -1 : enemy.Direction;
    }

    static int Move(int value, int direction)
    {
        int next = value + direction;
        return next % 8 == 0 ? next : next + direction;
    }

    public bool StepUntilLanding(Arena room)
    {
        Age++;
        if (X < Arena.Left && Direction < 0 || X >= Arena.Right && Direction > 0)
        {
            Direction = -Direction;
            path = Rebound[slot < Rebound.Length ? slot : 2];
            frame = 0;
            return false;
        }
        if (frame < path.Length)
        {
            var step = path[frame++];
            X = Move(X, Direction * step.X);
            Y = Move(Y, step.Y) & 255;
        }
        else if (frame == path.Length) frame++; // One tick to switch to vertical falling.
        else if (room.Supported(X, Y)) return true;
        else Y = (Y + 1) & 255;
        return false;
    }
}
