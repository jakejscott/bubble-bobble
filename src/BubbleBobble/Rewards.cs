namespace BubbleBobble;

sealed class Pickup(int x, int y, Prize prize, int lifetime, Cue sound)
{
    public readonly Prize Prize = prize;
    public readonly Cue Sound = sound;
    public int X = x, Y = y, Remaining = lifetime, Delay;
    public Tumble? Enemy;
    public bool Falling;
}

sealed partial class Game
{
    public readonly List<Pickup> Drops = [];
    static readonly int[] ExtraLives = [30000, 100000, 400000, 1000000, 2000000, 3000000, 4000000, 5000000];
    RewardProgress progress = new();
    Prize? upgrade;
    Prize food;

    void PrepareRewards()
    {
        Drops.Clear();
        upgrade = progress.NextUpgrade();
        // The first room uses a repeatable pick. Later rewards favour a quick clear.
        int top = Heroes.Count(h => h.Lives > 0) == 1 ? 29 : 39;
        int index = Round == 0 ? 1 + (Best / 10 + Heroes.Length * 7) % 16
            : Math.Max(0, top - progress.PreviousClearSeconds);
        food = Prizes.Food[index];
    }

    void Award(Hero h, int value)
    {
        h.Score = Math.Min(9999990, h.Score + value);
        Best = Math.Max(Best, h.Score);
        while (h.LivesEarned < ExtraLives.Length && h.Score >= ExtraLives[h.LivesEarned])
        {
            h.LivesEarned++;
            h.Lives++;
            Notes.Add(new(h.X, h.Y - 28, Tick, "1UP"));
            Sound?.Invoke(Cue.Life);
        }
    }

    void Defeat(Hero h, Monster e, int x, int y, Prize prize)
    {
        if (!Enemies.Remove(e)) return;
        Award(h, 1000);
        Drops.Add(new(x, y, prize, 480, Cue.Fruit) { Enemy = new(e, x, y) });
    }

    void ClearRewards()
    {
        progress.PreviousClearSeconds = Tick / 60;
        Drops.RemoveAll(p => p.Prize.Power != Upgrade.None);
        // Only bubbles already present at clear can leave a 700-point drop.
        foreach (var orb in Orbs)
            Bursts.Add(new(orb.X, orb.Y, Tick, orb.Kind == Element.Plain));
        Orbs.Clear();
        if (Prizes.ClearFood(Round, Heroes) is not { } prize) return;
        foreach (var pop in Bursts)
        {
            if (!pop.CanDrop) continue;
            int delay = PopDuration - (Tick - pop.Start);
            Drops.Add(new(pop.X, pop.Y, prize, ClearDelay, Cue.Collect) { Delay = delay, Falling = true });
        }
    }

    void RewardTick()
    {
        if (Tick == 420 && Clear == 0 && !Room.Final)
            Drops.Add(new(Room.BonusX, Room.BonusY, food, 600, Cue.Collect));
        if (Tick == 720 && Tick < Room.HurryAt - 180 && Clear == 0 && Enemies.Count > 0 && upgrade is { } power)
            Drops.Add(new(Room.PowerX, Room.PowerY, power, 900, Cue.Upgrade));

        for (int i = Drops.Count - 1; i >= 0; i--)
        {
            var item = Drops[i];
            if (item.Prize.Power != Upgrade.None && Tick >= Room.HurryAt - 180)
            {
                Drops.RemoveAt(i);
                continue;
            }
            if (item.Delay > 0 && --item.Delay > 0) continue;
            if (item.Enemy is { } enemy)
            {
                if (!enemy.StepUntilLanding(Room))
                {
                    if (enemy.Age >= 600) Drops.RemoveAt(i);
                    continue;
                }
                (item.X, item.Y) = (enemy.X, enemy.Y);
                item.Enemy = null;
            }
            var h = Heroes.FirstOrDefault(h => h.Active && Near(h.X, h.Y, item.X, item.Y, 13));
            if (h != null)
            {
                var prize = item.Prize;
                Award(h, prize.Points);
                h.Powers |= prize.Power;
                string label = prize.Power == Upgrade.None ? $"+{prize.Points}" : prize.Power.ToString().ToUpperInvariant();
                int y = item.Y;
                while (Notes.Any(n => Tick - n.Start < 30 && Near(n.X, n.Y, item.X, y, 12)))
                    y -= 12;
                Notes.Add(new(item.X, y, Tick, label));
                Sound?.Invoke(item.Sound);
                Drops.RemoveAt(i);
                continue;
            }
            if (item.Falling)
            {
                int before = item.Y;
                item.Y += 2;
                if (Land(item.X, before, ref item.Y)) item.Falling = false;
                else if (item.Y >= 256) item.Y -= 256;
            }
            if (--item.Remaining == 0) Drops.RemoveAt(i);
        }
    }
}
