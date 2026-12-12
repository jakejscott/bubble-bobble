namespace BubbleBobble;

enum Motion { Walking, Falling, Climbing, Leaping }

sealed class Monster(Spawn entry, int slot, int settle)
{
    public readonly Spawn Entry = entry;
    public readonly int Slot = slot;
    public int X = entry.X, Y = Arena.Top - 16, Direction = entry.Direction;
    public int Wait = entry.Delay, Settle = settle, Guard, FlightY = -1;
    public bool Entering = true, Captive, Furious;
    public Motion Motion;
    public int Progress, Phase;
    // Alternate patrol and climbing at different times for each spawn slot.
    static int Period(int index) => (10 + 120 * (index + 1)) & 255;
    int routeTime = Period(slot);
    public bool SeekLedge;
    public bool WindingUp => Motion == Motion.Climbing && Progress < 30;

    public void AdvanceRoute()
    {
        if (--routeTime > 0) return;
        SeekLedge = !SeekLedge;
        routeTime = Period(Slot);
    }

    public void Escape(int x, int y)
    {
        X = x;
        Y = y;
        Entering = Captive = false;
        Furious = true;
        Motion = Motion.Falling;
        FlightY = 1;
        Progress = Phase = 0;
        Guard = 18;
    }
}

sealed partial class Game
{
    Hero? EnemyTarget(Monster e)
    {
        var assigned = Heroes[e.Slot % Heroes.Length];
        if (assigned.Active) return assigned;
        foreach (var hero in Heroes)
            if (hero.Active) return hero;
        return null;
    }

    void MoveEnemy(Monster e)
    {
        if (e.Wait > 0 && --e.Wait > 0) return;
        if (e.Guard > 0) e.Guard--;
        if (e.Entering)
        {
            if (e.Y < e.Entry.Y) e.Y++;
            else if (e.Settle > 0) e.Settle--;
            e.Entering = e.Y < e.Entry.Y || e.Settle > 0;
            return;
        }

        int speed = Math.Min(40, Room.Speed + (e.Furious ? 6 : 0));
        int steps = Steps(e.Phase, speed);
        e.Phase = (e.Phase + 1) % 10;
        if (e.Entry.Kind == Species.Flyer)
        {
            for (int i = 0; i < steps; i++) Fly(e);
            return;
        }

        // Falling is one pixel per tick, independent of the horizontal speed.
        if (e.Motion == Motion.Falling)
        {
            if (Room.Supported(e.X, e.Y))
            {
                e.Motion = Motion.Walking;
                if (e.X == Arena.Left) e.Direction = 1;
                if (e.X == Arena.Right) e.Direction = -1;
            }
            else if (++e.Y > Height + 8) e.Y = Arena.Top;
            return;
        }
        if (e.WindingUp)
        {
            if (e.Progress == 0 && Room.Supported(e.X + e.Direction, e.Y - 40, 0)) e.X += e.Direction;
            e.Progress++;
            return;
        }

        var target = EnemyTarget(e);
        for (int i = 0; i < steps; i++)
        {
            if (e.Motion == Motion.Walking) Walk(e, target);
            else if (e.Motion == Motion.Climbing)
            {
                e.Y--;
                if (++e.Progress == 70) e.Motion = Motion.Falling;
            }
            else LeapAcross(e);
            if (e.WindingUp || e.Motion == Motion.Falling) break;
        }
    }

    void Walk(Monster e, Hero? target)
    {
        if (!Room.Supported(e.X, e.Y))
        {
            e.Motion = Motion.Falling;
            return;
        }
        if (e.X + e.Direction is < Arena.Left or > Arena.Right)
        {
            e.Direction *= -1;
            return;
        }

        int dy = target == null ? 0 : target.Y - e.Y;
        int dx = target == null ? 0 : target.X - e.X;
        if (target != null && dy <= 0)
        {
            // Commit before the leading foot leaves the shelf. A player below
            // instead draws the enemy off the edge into a straight drop.
            if (!Room.Supported(e.X + e.Direction * 9, e.Y, 0))
            {
                e.Motion = Motion.Leaping;
                e.Progress = 0;
                return;
            }
            bool above = dy <= -32;
            bool seek = e.SeekLedge || e.Furious || e.Entry.Kind == Species.Hopper;
            if (above && (seek || Math.Abs(dx) < 32) && Room.Supported(e.X, e.Y - 40, 0))
            {
                e.Motion = Motion.Climbing;
                e.Progress = 0;
                return;
            }
        }

        if (target != null && Math.Abs(dy) < 32 && Math.Abs(dx) >= 16 &&
            (e.Furious || (!e.SeekLedge && e.Y != Arena.Ground)))
            e.Direction = Math.Sign(dx);
        e.X += e.Direction;
        e.AdvanceRoute();
    }

    // Offsets from takeoff at successive landmarks in the low gap jump.
    static (int X, int Height) Arc(int step)
    {
        ReadOnlySpan<(int Time, int X, int Height)> points =
        [
            (0, 0, 0), (10, 5, 9), (22, 15, 16), (32, 24, 16),
            (37, 29, 16), (48, 40, 13), (56, 47, 9), (66, 52, 0)
        ];
        for (int i = 1; i < points.Length; i++)
        {
            var a = points[i - 1];
            var b = points[i];
            if (step > b.Time) continue;
            int duration = b.Time - a.Time;
            return (a.X + (step - a.Time) * (b.X - a.X) / duration,
                    a.Height + (step - a.Time) * (b.Height - a.Height) / duration);
        }
        return (52, 0);
    }

    static void LeapAcross(Monster e)
    {
        var from = Arc(e.Progress);
        var to = Arc(++e.Progress);
        int x = e.X + (to.X - from.X) * e.Direction;
        if (x is < Arena.Left or > Arena.Right)
        {
            e.Motion = Motion.Falling;
            return;
        }
        e.X = x;
        e.Y += from.Height - to.Height;
        if (e.Progress == 66) e.Motion = Motion.Falling;
    }

    void Fly(Monster e)
    {
        int x = e.X + e.Direction, y = e.Y + e.FlightY;
        bool side = x is < Arena.Left or > Arena.Right;
        bool shaft = y < Arena.Top || y > Arena.Ground;
        bool vertical = (y < Arena.Top && e.FlightY < 0 || y > Arena.Ground && e.FlightY > 0) && !Room.Vent(e.X);
        if (shaft && Room.Vent(e.X) && !Room.Vent(x)) side = true;
        foreach (var shelf in Room.Shelves)
        {
            if (e.Y + 8 > shelf.Y && e.Y - 8 < shelf.Y + 8 && !shelf.Supports(e.X) && shelf.Supports(x))
                side = true;
            if ((shelf.Supports(e.X) || shelf.Supports(x)) &&
                (e.FlightY > 0 ? e.Y + 8 == shelf.Y : e.Y - 8 == shelf.Y + 8))
                vertical = true;
        }
        if (side) e.Direction *= -1;
        if (vertical) e.FlightY *= -1;
        if (side || vertical) return;
        e.X = x;
        e.Y = y < Arena.Top - 16 ? Height : y > Height ? Arena.Top - 16 : y;
    }
}
