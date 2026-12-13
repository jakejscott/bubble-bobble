namespace BubbleBobble;

enum Missile { Rock, Flame, Bottle, Beam, Volley }

sealed class EnemyShot(Missile kind, int x, int y, int dx, int dy)
{
    public readonly Missile Kind = kind;
    public int X = x, Y = y, Age;
    public int Impact { get; private set; }

    public bool Advance(Arena room)
    {
        Age++;
        if (Kind == Missile.Beam)
        {
            if (Impact > 0) return ++Impact <= 30;
            Y += Game.ArcadeSteps(Age - 1, 15);
            if (Y > 232) Impact = 1;
            return true;
        }
        if (Kind == Missile.Volley)
        {
            // The fan is specified in tenths of a pixel per tick.
            X += Game.Steps(Age - 1, dx);
            Y += Game.Steps(Age - 1, dy);
        }
        else
        {
            X += dx;
            Y += dy;
        }
        if (X is < 16 or > 240 || Y is < 24 or > 232) return false;
        return Kind == Missile.Volley || room.OpenAt(X, Y);
    }
}

// Baron von Blubba alternates axes, pausing between 58-pixel runs.
// Each run is faster and the time spent waiting gradually decreases.
sealed class Baron(Hero target)
{
    public readonly Hero Target = target;
    public int X = target.Id == 0 ? 32 : 224;
    public int Y = target.Y > 136 ? 56 : 216;
    public int Facing = target.Id == 0 ? 1 : -1;
    public int Age;
    int rest = 180, wait = 210, speed = 10, distance, phase;
    bool horizontal;
    public bool Dangerous => Age > 30;

    public void Advance()
    {
        Age++;
        if (wait > 0) { wait--; return; }
        int dx = Target.X - X, dy = Target.Y - Y;
        if (distance == 0)
        {
            horizontal = !horizontal;
            if (Math.Abs(horizontal ? dx : dy) < 6) horizontal = !horizontal;
            speed = Math.Min(30, speed + 1);
        }
        int move = Math.Min(58 - distance, Game.Steps(phase++, speed));
        if (horizontal) X += Math.Clamp(dx, -move, move);
        else Y += Math.Clamp(dy, -move, move);
        if (dx != 0) Facing = Math.Sign(dx);
        distance += move;
        if (distance < 58 && Math.Abs(horizontal ? dx : dy) > move) return;
        distance = 0;
        rest = Math.Max(0, rest - 4);
        wait = rest;
    }
}

sealed partial class Game
{
    public readonly List<EnemyShot> Shots = [];
    public readonly List<Baron> Barons = [];
    int chaseAt, beamDelay;

    void StartHazards()
    {
        Shots.Clear();
        Barons.Clear();
        chaseAt = Room.ChaseAt;
        beamDelay = 120;
        Boss = Room.Final ? new() : null;
        if (Boss != null)
            foreach (var h in Heroes) h.Powers |= Upgrade.Rapid | Upgrade.Speed | Upgrade.Shoes;
    }

    void AdvanceHazards()
    {
        if (Boss != null) AdvanceBoss();
        if (!ClockUsed && Enemies.Count > 0 && Tick >= chaseAt)
        {
            foreach (var h in Heroes)
                if (h.Active && Barons.All(b => b.Target != h))
                {
                    Barons.Add(new(h));
                    Sound?.Invoke(Cue.Baron);
                }
            chaseAt = Tick + 660;
        }
        foreach (var b in Barons) b.Advance();
        // The invaders keep moving and fire together. The next volley waits
        // for the previous beams to finish flashing at the bottom.
        if (Enemies.Any(e => e.Entry.Kind == Species.Invader && !e.Entering && !e.Captive) &&
            !Shots.Any(s => s.Kind == Missile.Beam) && --beamDelay <= 0)
        {
            foreach (var e in Enemies)
                if (e.Entry.Kind == Species.Invader && !e.Entering && !e.Captive && e.Y < Arena.Ground)
                    Shots.Add(new(Missile.Beam, e.X, e.Y + 16, 0, 0));
            beamDelay = 1;
        }
        for (int i = Shots.Count - 1; i >= 0; i--)
            if (!Shots[i].Advance(Room)) Shots.RemoveAt(i);
    }

    bool Danger(Hero h) =>
        Barons.Any(b => b.Dangerous && Near(h.X, h.Y, b.X, b.Y, 11)) ||
        Shots.Any(s => s.Impact == 0 && Near(h.X, h.Y, s.X, s.Y, 10)) ||
        Boss is { Dangerous: true } boss && Near(h.X, h.Y, boss.X, boss.Y, 31);

    bool Attack(Monster e, Hero? target)
    {
        if (e.Reload > 0) { e.Reload--; return false; }
        if (target == null || e.Motion != Motion.Walking || !Room.Supported(e.X, e.Y)) return false;
        int dx = target.X - e.X, dy = target.Y - e.Y;
        if (e.Aim == 0)
        {
            bool ready = e.Entry.Kind switch
            {
                Species.Drunk => Math.Abs(dy) < 24,
                Species.Mighta or Species.Hidegons => Math.Abs(dy) < 12 && Math.Abs(dx) < 152,
                _ => false
            };
            if (!ready) return false;
            if (dx != 0) e.Direction = Math.Sign(dx);
            e.Aim = e.Furious ? 7 : 16;
            return true;
        }
        if (--e.Aim > 0) return true;
        int speed = e.Furious ? 3 : 2;
        var shot = e.Entry.Kind switch
        {
            Species.Drunk => new EnemyShot(Missile.Bottle, e.X, e.Y, (speed + 1) * e.Direction, 0),
            Species.Hidegons => new EnemyShot(Missile.Flame, e.X, e.Y, (speed + 1) * e.Direction, 0),
            _ => new EnemyShot(Missile.Rock, e.X, e.Y, speed * e.Direction, 0)
        };
        Shots.Add(shot);
        e.Reload = e.Furious ? 54 : 112;
        return true;
    }
}
