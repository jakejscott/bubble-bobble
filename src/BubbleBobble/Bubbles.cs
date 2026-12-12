namespace BubbleBobble;

sealed class Orb(int x, int y, int direction, Element kind = Element.Plain)
{
    public int X = x, Y = y, Direction = direction;
    public int Range = direction == 0 ? 0 : 66, Speed = 3;
    public int Time = 540, Age;
    public Wind Flow = Wind.Up;
    public int Player;
    public readonly Element Kind = kind;
    public Monster? Prisoner;
    public bool Flying => Range > 0;
    public bool Flashes => Time <= 240 && Prisoner != null;
}

sealed partial class Game
{
    public readonly List<Orb> Orbs = [];
    public const int Limit = 24;

    void Shoot(Hero h)
    {
        h.Latched = true;
        h.Cooldown = h.Powered(Prize.Rapid) ? 10 : 20;
        if (Orbs.Count >= Limit) return;
        h.Spit = 12;
        var shot = new Orb(h.X & ~1, h.Y, h.Facing) { Player = h.Id };
        // Vary empty bubble lifetimes from 8 to 15 seconds, reproducibly.
        shot.Time = 60 * (8 + ((Tick + h.Id + Orbs.Count * 3) & 7));
        if (h.Powered(Prize.Range)) shot.Range = 104;
        Orbs.Add(shot);
        Sound?.Invoke(Cue.Blow);
    }

    void BubbleTick()
    {
        if (Room.Special != Element.Plain && Tick % 330 == 150 && Clear == 0 &&
            Orbs.Count < Limit && Orbs.Count(b => b.Kind != Element.Plain) < 3)
            Orbs.Add(new(Tick % 660 < 330 ? 88 : 168, Arena.Ground, 0, Room.Special));

        foreach (var b in Orbs.ToArray())
        {
            b.Age++;
            if (b.Flying)
            {
                Monster? hit = Enemies.FirstOrDefault(e => e.Wait == 0 && !e.Captive &&
                    Near(e.X, e.Y, b.X, b.Y, 14));
                if (hit == null)
                {
                    int move = Math.Min(b.Age == 1 ? 2 : b.Speed, b.Range);
                    int end = b.X + move * b.Direction;
                    b.X = Math.Clamp(end, Arena.Left, Arena.Right);
                    b.Range = end == b.X ? b.Range - move : 0;
                    continue;
                }
                hit.Captive = true;
                b.Prisoner = hit;
                b.Range = 0;
                b.Time = Room.TrapSeconds * 60;
                b.Y = Math.Clamp(b.Y, Arena.Top, Arena.Ground);
                if (b.Age > 1) b.X = Math.Clamp(b.X + b.Direction, Arena.Left, Arena.Right);
            }
            else if (--b.Time <= 0)
            {
                if (b.Prisoner is { } e)
                {
                    e.Escape(b.X, b.Y);
                }
                Notes.Add(new(b.X, b.Y, Tick, "", true));
                Orbs.Remove(b);
                continue;
            }
            Drift(b);
        }
        SeparateBubbles();
        // A group pop can consume other slots before they get their turn.
        foreach (var b in Orbs.ToArray())
        {
            if (b.Flying || !Orbs.Contains(b)) continue;
            foreach (var h in Heroes)
            {
                if (!h.Active || Riding(h) || Math.Abs(b.Y - h.Y) >= 12) continue;
                if (h.Held && h.Y < b.Y && (h.Falling > 0 || h.Air >= 33)) continue;
                int forward = (b.X - h.X) * h.Facing;
                if (forward is > 5 and < 15 && h.Air == 0 && h.Falling == 0 &&
                    b.X + h.Facing is >= Arena.Left and <= Arena.Right)
                {
                    b.X += h.Facing;
                    if (!h.Moving) h.X = Math.Clamp(h.X - h.Facing, Arena.Left, Arena.Right);
                    continue;
                }
                if (Math.Abs(forward) >= 12) continue;
                Burst(h, b);
                break;
            }
        }
    }

    void Drift(Orb b)
    {
        int steps = Steps(b.Age + 2, Room.FlowSpeed);
        for (int i = 0; i < steps; i++)
        {
            bool sideways = b.Flow is Wind.Left or Wind.Right;
            if ((sideways ? b.X : b.Y) % 8 == 0)
            {
                Wind next = Room.Current(b.X, b.Y);
                if (next != b.Flow) { b.Flow = next; continue; }
            }
            if (sideways)
            {
                b.X = Math.Clamp(b.X + (b.Flow == Wind.Right ? 1 : -1), Arena.Left, Arena.Right);
                if (b.Y > Arena.Top + 12) b.Y--;
            }
            else b.Y += b.Flow == Wind.Up ? -1 : 1;
            if (b.Y < Arena.Top - 6 && Room.Vent(b.X)) b.Y = Arena.Ground;
            if (!Room.Vent(b.X)) b.Y = Math.Max(Arena.Top, b.Y);
        }
    }

    void SeparateBubbles()
    {
        for (int i = 0; i < Orbs.Count; i++)
        {
            var a = Orbs[i];
            if (a.Flying) continue;
            for (int j = i + 1; j < Orbs.Count; j++)
            {
                var b = Orbs[j];
                if (b.Flying || !Near(a.X, a.Y, b.X, b.Y, 13)) continue;
                // Push the leading bubble up until the column reaches the collector.
                var (upper, lower) = a.Y <= b.Y ? (a, b) : (b, a);
                if (upper.Y > Arena.Top + 24 && upper.Y != lower.Y)
                {
                    upper.Y--;
                    continue;
                }
                var (left, right) = a.X <= b.X ? (a, b) : (b, a);
                if (left.X > Arena.Left) left.X--;
                if (right.X < Arena.Right) right.X++;
            }
        }
    }

    bool Contact(Hero h, int before, bool descending)
    {
        foreach (var b in Orbs)
        {
            if (b.Flying || Math.Abs(h.X - b.X) >= 12) continue;
            int gap = b.Y - h.Y;
            if (descending)
            {
                if (gap < 12 || gap >= 22 || before > b.Y - 12) continue;
                if (h.Held && h.Y >= Arena.Top + 6)
                {
                    Award(h, 10);
                    Leap(h);
                    return true;
                }
                // Wait for the smaller overlap to break an orb when jump is released.
            }
            else if (gap is > -14 and <= 0)
            {
                Burst(h, b);
                return false;
            }
        }
        return false;
    }

    public static int GroupBonus(int n) => n < 2 ? 0 : 2000 << Math.Min(5, n - 2);

    public void Burst(Hero h, Orb first)
    {
        int enemies = 0;
        Orb? next = first;
        while (next != null && Orbs.Remove(next))
        {
            var b = next;
            if (b.Prisoner is { } e)
            {
                Defeat(h, e, b.X, b.Y, Prize.Fruit, enemies++);
            }
            else
            {
                Award(h, 10);
                if (b.Kind != Element.Plain) Effects.Add(new(b.Kind, b.X, b.Y, -h.Facing, h));
            }
            Notes.Add(new(b.X, b.Y, Tick, "", true));
            // Follow one new anchor in slot order, instead of flooding every branch.
            next = Orbs.FirstOrDefault(o => !o.Flying && Near(o.X, o.Y, b.X, b.Y, 20));
        }
        if (enemies > 1)
        {
            int points = GroupBonus(enemies);
            Award(h, points);
            Notes.Add(new(h.X, h.Y - 12, Tick, $"{enemies}x +{points}"));
        }
        Sound?.Invoke(enemies > 1 ? Cue.Bonus : Cue.Pop);
    }
}
