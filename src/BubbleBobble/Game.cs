namespace BubbleBobble;

enum Scene { Title, Select, Story, Playing, Paused, Lost, Won }
enum Cue
{
    Jump, Blow, Pop, Hurt, Clear, Collect, Bonus, Start, Fruit, Upgrade, Life, Chain,
    Hurry, Baron, Volley, Bomb, Letter, BigFood
}
readonly record struct Input(int Move, bool Jump, bool Fire);
readonly record struct Floater(int X, int Y, int Start, int Player, int Value, bool Large = false);
sealed class Hero(int id)
{
    public readonly int Id = id;
    public int Score, Lives = 3, LivesEarned;
    public int Letters;
    public int X, Y, Facing, Air, Falling, Shield, Down, Stun, Cooldown, Spit;
    public int LaunchDirection, Steering;
    public bool Moving, Held, Latched, Thunder;
    public Upgrade Powers;
    public bool Active => Lives > 0 && Down == 0;
    public int StartX => Id == 0 ? 32 : 224;
    public bool Powered(Upgrade power) => (Powers & power) != 0;

    public void Spawn(int shield)
    {
        X = StartX;
        Facing = Id == 0 ? 1 : -1;
        Y = Arena.Ground;
        Shield = shield;
        Air = LaunchDirection = Steering = Falling = Down = Cooldown = Spit = Stun = 0;
        Moving = Held = Latched = false;
    }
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
    public Campaign Campaign { get; private set; }
    public Arena[] Rooms => Campaign == Campaign.Super ? ArcadeRounds.Super : ArcadeRounds.Normal;
    public Arena Room => Rooms[Round];
    public Hero[] Heroes { get; private set; } = [];
    public readonly List<Monster> Enemies = [];
    public readonly List<Floater> Notes = [];
    public event Action<Cue>? Sound;

    public void Begin(int players, int round = 0, Campaign campaign = Campaign.Arcade)
    {
        UiTick = 0;
        Campaign = campaign;
        Heroes = players == 2 ? [new(0), new(1)] : [new(0)];
        progress = new();
        pendingLetters = letterPhase = 0;
        Load(round);
        Sound?.Invoke(Cue.Start);
    }

    void Load(int round, bool descend = false)
    {
        Round = round;
        Tick = Clear = Warning = 0;
        Scene = Scene.Playing;
        Enemies.Clear();
        ResetSpecials();
        ExtendPlayer = null;
        ExtendTick = 0;
        foreach (var h in Heroes) h.Powers &= ~Upgrade.Rings;
        foreach (var s in Room.Wave) Enemies.Add(new(s, Enemies.Count, round == 0 ? 0 : 180));
        StartHazards();
        DescentTick = -1;
        if (descend) BeginDescent();
        else foreach (var h in Heroes) h.Spawn(0);
        Orbs.Clear();
        Bursts.Clear();
        Effects.Clear();
        PrepareRewards();
        Notes.Clear();
    }

    public void Title() { Scene = Scene.Title; UiTick = 0; }
    public void Pause()
    {
        if (Scene == Scene.Paused) Scene = Scene.Playing;
        else if (Scene == Scene.Playing) Scene = Scene.Paused;
    }

    public void Step(Input one, Input two = default)
    {
        if (Scene != Scene.Playing) return;
        letterPhase = (letterPhase + 1) % 6;
        if (Extending) { StepExtend(); return; }
        if (Warping) { StepWarp(); return; }
        if (Descending) { StepDescent(); return; }
        if (Warning > 0) { Warning--; return; }
        Tick++;
        Notes.RemoveAll(p => Tick - p.Start > (p.Large ? 100 : 52));
        Bursts.RemoveAll(p => Tick - p.Start >= PopDuration);
        if (!ClockUsed && BombAge < 0 && Tick == Room.HurryAt && Clear == 0)
        {
            Warning = 89;
            foreach (var e in Enemies) e.Furious = true;
            Sound?.Invoke(Cue.Hurry);
        }
        foreach (var h in Heroes)
        {
            if (h.Down > 0)
            {
                if (--h.Down == 0 && --h.Lives > 0)
                {
                    h.Spawn(100);
                    if (Boss != null) h.Powers = Upgrade.Speed | Upgrade.Rapid | Upgrade.Shoes;
                }
                continue;
            }
            if (h.Active) Control(h, h.Id == 0 ? one : two);
            if (Extending) return;
        }
        if (Heroes.All(h => h.Lives == 0)) { Scene = Scene.Lost; return; }
        StepSpecials();
        if (!Frozen)
            foreach (var e in Enemies)
                if (!e.Captive) MoveEnemy(e);
        BubbleTick();
        if (Extending) return;
        EffectTick();
        if (!Frozen) AdvanceHazards();
        RewardTick();
        if (Warping || BombAge == 0) return;
        foreach (var h in Heroes)
        {
            if (!h.Active || h.Shield > 0 || Riding(h)) continue;
            if (!Danger(h) && !Enemies.Any(e => !e.Captive && !e.Entering && e.Guard == 0 &&
                Near(e.X, e.Y, h.X, h.Y, 10))) continue;
            h.Down = 186;
            progress.LoseLife();
            h.Powers = Upgrade.None;
            ResetThunder(h);
            Barons.RemoveAll(b => b.Target == h);
            // Losing a life ends escape anger. Hurry-up speed lasts for the room.
            if (ClockUsed || Tick < Room.HurryAt)
                foreach (var e in Enemies) e.Furious = false;
            Sound?.Invoke(Cue.Hurt);
        }
        if (Enemies.Count != 0 || Boss != null || BombAge >= 0) return;
        if (Clear == 0)
        {
            Clear = ClearDelay;
            progress.ClearRound();
            Shots.Clear();
            Barons.Clear();
            ClearRewards();
            Sound?.Invoke(Cue.Clear);
        }
        else if (--Clear == 0)
        {
            if (Round + 1 == Rooms.Length) Scene = Scene.Won;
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

    // The speed table at $11CE repeats at most every ten frames. Each set
    // bit adds one pixel to the whole-number part, low bit first.
    public static int ArcadeSteps(int phase, int speed)
    {
        ReadOnlySpan<int> extra =
        [
            0, 0x001, 0x021, 0x049, 0x0a5, 0x155, 0x2b5, 0x2db, 0x1ef, 0x1ff,
            0, 0x200, 0x210, 0x111, 0x252, 0x2aa, 0x2b5, 0x0ef, 0x3de, 0x1ff,
            0, 0x001, 0x210, 0x111, 0x252, 0x2aa, 0x2b5, 0x0ef, 0x3de, 0x3df
        ];
        int index = speed < 30 ? speed : 20 + speed % 10;
        return speed / 10 + ((extra[index] >> (phase % 10)) & 1);
    }

    // $4B0F advances horizontal momentum on the marked jump substeps.
    static bool JumpMoves(int step)
    {
        ReadOnlySpan<byte> move =
        [
            0, 0, 1, 0, 1, 0, 0, 0, 1, 1, 0, 1, 1, 0, 1, 1,
            0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 1, 1, 1,
            0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 1, 1, 0, 1, 1, 0,
            1, 1, 0, 1, 1, 0, 0, 0, 1, 0, 1, 0, 0
        ];
        return move[step] != 0;
    }

    static bool Near(int x, int y, int u, int v, int threshold) =>
        Math.Abs(x - u) < threshold && Math.Abs(y - v) < threshold;

    void Leap(Hero h)
    {
        progress.Jumps++;
        if (h.Powered(Upgrade.JumpRing)) Award(h, 500);
        h.Air = 1;
        h.LaunchDirection = h.Moving ? h.Facing : 0;
        h.Falling = 0;
        Sound?.Invoke(Cue.Jump);
    }

    void Control(Hero h, Input keys)
    {
        if (h.Shield > 0) h.Shield--;
        if (h.Spit > 0) h.Spit--;
        if (h.Stun > 0) { h.Stun--; keys = default; }
        if (Riding(h)) return;
        h.Moving = keys.Move != 0;
        if (h.Moving) h.Facing = keys.Move;
        if (keys.Jump && !h.Held && h.Air == 0 && Room.Supported(h.X, h.Y)) Leap(h);
        h.Held = keys.Jump;
        int steps = ArcadeSteps(Tick - 1, h.Powered(Upgrade.Shoes) ? 19 : 12);
        if ((h.Air != 0 || h.Falling != 0) && ++h.Steering == 3)
        {
            h.Steering = 0;
            if (keys.Move != 0 && Room.CanSteer(h.X, h.Y, keys.Move)) h.X += keys.Move;
        }
        for (int i = 0; i < steps; i++)
        {
            if (h.Air != 0)
            {
                int dir = h.LaunchDirection;
                if (dir != 0 && !Room.CanJumpAcross(h.X, h.Y, dir, JumpDelta(h.Air - 1) > 0))
                    h.LaunchDirection = 0;
                if (JumpMoves(h.Air - 1)) h.X += h.LaunchDirection;
            }
            else if (h.Falling == 0 && keys.Move != 0 && Room.OpenAt(h.X + keys.Move * 8, h.Y))
            {
                h.X += keys.Move;
                progress.Distance++;
                if (i == 0 && h.Powered(Upgrade.WalkRing)) Award(h, 10);
            }
            if (h.Air == 0 && Room.Supported(h.X, h.Y))
            {
                h.Falling = 0;
                continue;
            }
            if (h.Air == 0) h.Falling++;
            int dy = h.Air != 0 ? JumpDelta(h.Air++ - 1) : 1;
            if (h.Air > 61) h.Air = 0;
            int before = h.Y;
            h.Y += dy;
            if (h.Y < Arena.Top && before >= Arena.Top && !Room.Vent(h.X)) { h.Y = Arena.Top; h.Air = 0; }
            if (dy >= 0 && Contact(h, before, true)) break;
            if (dy < 0)
            {
                Contact(h, before, false);
                if (Extending) return;
            }
            if (dy > 0 && Land(h.X, before, ref h.Y)) h.Air = h.Falling = 0;
            if (h.Y >= 256) { h.Y -= 256; h.Air = 0; }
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
}
