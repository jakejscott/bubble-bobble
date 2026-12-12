namespace BubbleBobble;

sealed class Orb(int x, int y, int direction, Element kind = Element.Plain)
{
    public int X = x, Y = y, Direction = direction;
    public int Range = direction == 0 ? 0 : 66, Speed = 3;
    public int Time = 540, Age;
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
        if (h.Powered(Prize.Range)) shot.Range = 104;
        Orbs.Add(shot);
        Sound?.Invoke(Cue.Blow);
    }

    void BubbleTick()
    {
        if (Room.Special != Element.Plain && Tick % 330 == 150 && Clear == 0 &&
            Orbs.Count < Limit && Orbs.Count(b => b.Kind != Element.Plain) < 3)
            Orbs.Add(new(Tick % 660 < 330 ? 88 : 168, Arena.Ground, 0, Room.Special));

        // A group pop can consume other slots before they get their turn.
        foreach (var b in Orbs.ToArray())
        {
            if (!Orbs.Contains(b)) continue;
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
            }
            else if (--b.Time <= 0)
            {
                if (b.Prisoner is { } e)
                {
                    e.X = b.X;
                    e.Y = b.Y;
                    e.Furious = true;
                    e.Entering = e.Captive = false;
                    e.Jump = 0;
                    e.Guard = 18;
                }
                Notes.Add(new(b.X, b.Y, Tick, "", true));
                Orbs.Remove(b);
                continue;
            }
            Drift(b);
            foreach (var h in Heroes)
            {
                if (!h.Active || Riding(h) || !Near(b.X, b.Y, h.X, h.Y, 12)) continue;
                if (h.Held && h.Y < b.Y && (h.Falling > 0 || h.Air >= 33)) continue;
                if (h.Moving && Math.Abs(b.Y - h.Y) < 7 && (b.X - h.X) * h.Facing > 7 &&
                    b.X is > Arena.Left and < Arena.Right)
                {
                    b.X += h.Facing;
                    continue;
                }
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
            var wind = Room.Current(b.X, b.Y);
            int x = b.X, y = b.Y;
            if (wind == Wind.Up) y--;
            if (wind == Wind.Down) y++;
            if (wind == Wind.Right) x++;
            if (wind == Wind.Left) x--;
            if (y < Arena.Top - 6 && Room.Vent(x)) y = Arena.Ground;
            if (!Room.Vent(x)) y = Math.Max(Arena.Top, y);
            // Compressed groups stay close enough to chain, but remain visible.
            var other = Orbs.FirstOrDefault(o => o != b && !o.Flying && Near(x, y, o.X, o.Y, 12));
            if (other != null)
            {
                x = b.X + (b.X == other.X ? (b.Age % 2 == 0 ? 1 : -1) : Math.Sign(b.X - other.X));
                if (Math.Abs(b.X - other.X) >= 8) y = b.Y + (b.Y < other.Y ? -1 : 1);
            }
            b.X = Math.Clamp(x, Arena.Left, Arena.Right);
            b.Y = Math.Clamp(y, Arena.Top - 6, Arena.Ground);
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
