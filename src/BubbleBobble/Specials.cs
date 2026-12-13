namespace BubbleBobble;

sealed partial class Game
{
    // The clock stops the round timer for the room. Enemy movement has a
    // separate 600-frame countdown at $FC78.
    int clockAt = -1;
    bool ClockUsed => clockAt >= 0;
    int RoundSeconds => (ClockUsed ? clockAt : Tick) / 60;
    public bool Frozen => ClockUsed && Tick - clockAt < 600;
    public int EnemyTick => ClockUsed ? Tick - Math.Min(600, Tick - clockAt) : Tick;
    public int BombAge { get; private set; } = -1;
    int letterBonus;

    int warpTarget, warpAge;
    public bool Warping => warpTarget > Round;
    const int WarpDelay = 84, BoardTicks = 40, WarpRelease = 51;
    public bool WarpScroll => Warping && warpAge >= WarpDelay;
    int ScrollAge => Math.Max(0, warpAge - WarpDelay);
    public int WarpBoard => Warping ? Math.Min(warpTarget, Round + ScrollAge / BoardTicks) : Round;
    public int WarpOffset => WarpBoard == warpTarget ? 0 : Math.Max(0, (ScrollAge % BoardTicks - 8) * 8);

    void ResetSpecials()
    {
        clockAt = BombAge = letterBonus = -1;
        warpTarget = warpAge = 0;
    }

    void TakeUpgrade(Hero hero, Prize prize)
    {
        progress.Collect(prize);
        if (prize.LetterBonus >= 0) letterBonus = prize.LetterBonus;
        hero.Powers |= prize.Power;
        switch (prize.Effect)
        {
            case Special.Clock:
                clockAt = Tick;
                break;
            case Special.Bomb:
                BombAge = 0;
                break;
            case Special.Umbrella3: BeginWarp(3); break;
            case Special.Umbrella5: BeginWarp(5); break;
            case Special.Umbrella7: BeginWarp(7); break;
        }
    }

    void StepSpecials()
    {
        if (BombAge < 0) return;
        if (++BombAge == 1)
        {
            Sound?.Invoke(Cue.Bomb);
            Shots.Clear();
            Barons.Clear();
            foreach (var orb in Orbs)
                if (orb.Prisoner is { } captive) (captive.X, captive.Y) = (orb.X, orb.Y);
            Orbs.RemoveAll(b => b.Prisoner != null);
            // A bomb awards the diamond on collection, without the usual
            // 1,000 points for bursting a trapped monster.
            foreach (var e in Enemies)
            {
                Drops.Add(new(e.X, e.Y, Prizes.Diamond, 480, Cue.Fruit) { Enemy = new(e, e.X, e.Y), Delay = 4 });
            }
            Enemies.Clear();
        }
        if (BombAge == 2) Sound?.Invoke(Cue.Pop);
        if (BombAge >= 123) BombAge = -1;
    }

    void BeginWarp(int rooms)
    {
        warpTarget = Math.Min(Rooms.Length - 1, Round + rooms);
        progress.PreviousClearSeconds = RoundSeconds;
    }

    void StepWarp()
    {
        // $0A42 scrolls eight pixels per frame, with eight setup frames per
        // board. Skipped rounds never spawn enemies or consume reward counters.
        warpAge++;
        if (ScrollAge < (warpTarget - Round) * BoardTicks + WarpRelease) return;
        // A co-op partner already in the death animation still loses that life.
        foreach (var h in Heroes)
            if (h.Down > 0) h.Lives--;
        Load(warpTarget);
    }
}
