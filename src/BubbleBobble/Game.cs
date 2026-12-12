namespace BubbleBobble;

enum Scene { Title, Playing, Paused, Lost, Won }
enum Cue { Jump, Blow, Pop, Hurt, Clear, Collect, Bonus, Start }
readonly record struct Input(int Move, bool Jump, bool Fire);
readonly record struct Floater(int X, int Y, int Start, string Label, bool Burst = false);
sealed class Hero(int id)
{
    public readonly int Id = id;
    public int Score, Lives = 3, NextLife = 30000;
    public int X, Y, Facing, Air, Falling, Shield, Down, Stun, Cooldown, Spit, Boost;
    public bool Moving, Held, Latched;
    public Prize Power;
    public bool Active => Lives > 0 && Down == 0;
    public int StartX => Id == 0 ? 32 : 224;
    public bool Powered(Prize p) => Boost > 0 && Power == p;

    public void Spawn(int shield)
    {
        X = StartX;
        Facing = Id == 0 ? 1 : -1;
        Y = Arena.Ground;
        Shield = shield;
        Air = Falling = Down = Cooldown = Spit = Stun = 0;
        Moving = Held = Latched = false;
    }
}

sealed class Monster(Spawn s)
{
    public readonly Spawn Entry = s;
    public int X = s.X, Y = Arena.Top - 16, Direction = s.Direction, Wait = s.Delay;
    public int Jump, Fall, Guard;
    public bool Entering = true, Captive, Furious;
}

sealed partial class Game
{
    public const int Width = 256, Height = 240, ClearDelay = 426;
    public Scene Scene { get; private set; }
    public int Round { get; private set; }
    public int Tick { get; private set; }
    public int Clear { get; private set; }
    public int Warning { get; private set; }
    public int Best { get; private set; }
    public Arena Room => Rounds.All[Round];
    public Hero[] Heroes { get; private set; } = [];
    public readonly List<Monster> Enemies = [];
    public readonly List<Floater> Notes = [];
    public event Action<Cue>? Sound;

    public void Begin(int players, int round = 0)
    {
        Heroes = players == 2 ? [new(0), new(1)] : [new(0)];
        Load(round);
        Sound?.Invoke(Cue.Start);
    }

    void Load(int round, bool descend = false)
    {
        Round = round;
        Tick = Clear = Warning = 0;
        Scene = Scene.Playing;
        Enemies.Clear();
        foreach (var s in Room.Wave) Enemies.Add(new(s));
        DescentTick = -1;
        if (descend) BeginDescent();
        else foreach (var h in Heroes) h.Spawn(0);
        Orbs.Clear();
        Effects.Clear();
        Drops.Clear();
        Notes.Clear();
    }

    public void Title() => Scene = Scene.Title;
    public void Pause()
    {
        if (Scene == Scene.Paused) Scene = Scene.Playing;
        else if (Scene == Scene.Playing) Scene = Scene.Paused;
    }

    public void Step(Input one, Input two = default)
    {
        if (Scene != Scene.Playing) return;
        if (Descending) { StepDescent(); return; }
        if (Warning > 0) { Warning--; return; }
        Tick++;
        Notes.RemoveAll(p => Tick - p.Start > 52);
        if (Tick == 1800 && Clear == 0)
        {
            Warning = 89;
            foreach (var e in Enemies) e.Furious = true;
            Sound?.Invoke(Cue.Hurt);
        }
        foreach (var h in Heroes)
        {
            if (h.Down > 0)
            {
                if (--h.Down == 0 && --h.Lives > 0) h.Spawn(100);
                continue;
            }
            if (h.Active) Control(h, h.Id == 0 ? one : two);
        }
        if (Heroes.All(h => h.Lives == 0)) { Scene = Scene.Lost; return; }
        foreach (var e in Enemies)
            if (!e.Captive) MoveEnemy(e);
        BubbleTick();
        EffectTick();
        RewardTick();
        foreach (var h in Heroes)
        {
            if (!h.Active || h.Shield > 0 || Riding(h)) continue;
            if (!Enemies.Any(e => !e.Captive && !e.Entering && e.Guard == 0 &&
                Near(e.X, e.Y, h.X, h.Y, 10))) continue;
            h.Down = 186;
            h.Boost = 0;
            Sound?.Invoke(Cue.Hurt);
        }
        if (Enemies.Count != 0) return;
        if (Clear == 0)
        {
            Clear = ClearDelay;
            Sound?.Invoke(Cue.Clear);
        }
        else if (--Clear == 0)
        {
            if (Round + 1 == Rounds.All.Length) Scene = Scene.Won;
            else Load(Round + 1, descend: true);
        }
    }

    // The vertical path is measured in movement substeps, not video frames.
    public static int JumpDelta(int t) => t switch
    {
        < 16 => -2,
        < 25 => -1,
        < 27 => 0,
        27 => -1,
        < 33 => 0,
        33 => 1,
        < 36 => 0,
        < 45 => 1,
        _ => 2
    };
    public static int Steps(int phase, int speed) =>
        (phase + 1) * speed / 10 - phase * speed / 10;
    static bool Near(int x, int y, int u, int v, int threshold) =>
        Math.Abs(x - u) < threshold && Math.Abs(y - v) < threshold;

    void Leap(Hero h)
    {
        h.Air = 1;
        h.Falling = 0;
        Sound?.Invoke(Cue.Jump);
    }

    void Control(Hero h, Input keys)
    {
        if (h.Shield > 0) h.Shield--;
        if (h.Spit > 0) h.Spit--;
        if (h.Boost > 0) h.Boost--;
        if (h.Stun > 0) { h.Stun--; keys = default; }
        if (Riding(h)) return;
        h.Moving = keys.Move != 0;
        if (h.Moving) h.Facing = keys.Move;
        if (keys.Jump && !h.Held && h.Air == 0 && Room.Supported(h.X, h.Y)) Leap(h);
        h.Held = keys.Jump;
        int steps = Steps(Tick - 1, h.Powered(Prize.Boots) ? 16 : 12);
        for (int i = 0; i < steps; i++)
        {
            h.X = Math.Clamp(h.X + keys.Move, Arena.Left, Arena.Right);
            if (h.Air == 0 && Room.Supported(h.X, h.Y)) continue;
            int dy = h.Air != 0 ? JumpDelta(h.Air++ - 1) : Math.Min(3, 1 + h.Falling++ / 10);
            if (h.Air > 61) h.Air = 0;
            int before = h.Y;
            h.Y += dy;
            if (h.Y < Arena.Top && before >= Arena.Top) { h.Y = Arena.Top; h.Air = 0; }
            if (dy >= 0 && Contact(h, before, true)) break;
            if (dy < 0) Contact(h, before, false);
            if (dy > 0 && Land(h.X, before, ref h.Y)) h.Air = h.Falling = 0;
            if (h.Y > Height + 8) { h.Y = Arena.Top; h.Falling = h.Air = 0; }
        }
        if (h.Cooldown > 0) h.Cooldown--;
        else if (!keys.Fire) h.Latched = false;
        else if (!h.Latched) Shoot(h);
    }

    bool Land(int x, int before, ref int y, int radius = 7)
    {
        foreach (var s in Room.Shelves)
        {
            int center = s.Y - 8;
            if (before > center || y < center || !s.Supports(x, radius)) continue;
            y = center;
            return true;
        }
        return false;
    }

    void MoveEnemy(Monster e)
    {
        if (e.Wait > 0 && --e.Wait > 0) return;
        if (e.Guard > 0) e.Guard--;
        if (e.Entering)
        {
            if (++e.Y >= e.Entry.Y) e.Entering = false;
            return;
        }
        var target = Heroes.Where(h => h.Active).MinBy(h => Math.Abs(h.X - e.X) + Math.Abs(h.Y - e.Y));
        int speed = Math.Min(40, Room.Speed + (e.Furious ? 6 : 0));
        int count = Steps(Tick - 1, speed);
        if (e.Entry.Kind == Species.Flyer)
        {
            if (target != null && Tick % 72 == 0)
                e.Direction = target.X < e.X ? -1 : 1;
            if (target != null && Tick % 3 == 0) e.Y += Math.Sign(target.Y - e.Y);
            if (Tick % 4 == 0) e.Y += Tick % 96 < 48 ? 1 : -1;
            e.Y = Math.Clamp(e.Y, Arena.Top, Arena.Ground);
            for (int i = 0; i < count; i++) Walk(e);
            return;
        }
        if (e.Jump == 0 && !Room.Supported(e.X, e.Y))
        {
            e.Y++;
            e.Fall++;
            if (e.Y > Height + 8) e.Y = Arena.Top;
            return;
        }
        if (e.Fall > 0)
        {
            e.Fall = 0;
            if (target != null && e.Entry.Kind == Species.Hopper)
                e.Direction = target.X < e.X ? -1 : 1;
        }
        if (e.Jump == 0 && e.Y > Arena.Top + 32 && target != null &&
            (e.Entry.Kind == Species.Hopper || e.Furious) && Tick % 90 == e.Entry.Delay % 90)
        {
            e.Direction = target.X < e.X ? -1 : 1;
            if (target.Y < e.Y || e.Entry.Kind == Species.Hopper) e.Jump = 1;
        }
        for (int i = 0; i < count; i++)
        {
            Walk(e);
            if (e.Jump == 0) continue;
            int before = e.Y;
            e.Y += JumpDelta(e.Jump++ - 1);
            if (e.Y < Arena.Top) { e.Y = Arena.Top; e.Jump = 0; }
            if (e.Jump > 61 || e.Y > before && Land(e.X, before, ref e.Y)) e.Jump = 0;
        }
    }

    static void Walk(Monster e)
    {
        if (e.X + e.Direction is < Arena.Left or > Arena.Right) e.Direction *= -1;
        e.X += e.Direction;
    }
}
