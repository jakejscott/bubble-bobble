namespace BubbleBobble;

enum Prize { Fruit, Blue, Gold, Red, Rapid, Range, Boots }

sealed class Pickup(int x, int y, Prize prize, int art, int drift = 0)
{
    public readonly Prize Kind = prize;
    public readonly int Art = art;
    public int X = x, Y = y, Age, DX = drift;
    public bool Landed;
}

sealed partial class Game
{
    public readonly List<Pickup> Drops = [];
    static readonly int[] Fruit = [0xc84, 0xc88, 0xc8c, 0xc90, 0xc94, 0xc98, 0xf80, 0xf84, 0xf88, 0xf90, 0xf94, 0xf98];

    void Award(Hero h, int value)
    {
        h.Score += value;
        Best = Math.Max(Best, h.Score);
        if (h.Score < h.NextLife) return;
        h.NextLife += 100000;
        h.Lives++;
        Notes.Add(new(h.X, h.Y - 20, Tick, "1UP"));
    }

    void Defeat(Hero h, Monster e, int x, int y, Prize prize, int rank = 0)
    {
        if (!Enemies.Remove(e)) return;
        Award(h, 1000);
        int art = prize switch
        {
            Prize.Blue => 0xc9c,
            Prize.Gold => 0xca4,
            Prize.Red => 0xca8,
            _ => Fruit[(Round + rank + (int)e.Entry.Kind) % Fruit.Length]
        };
        Drops.Add(new(x, y, prize, art, rank % 2 == 0 ? -1 : 1));
    }

    void RewardTick()
    {
        if (Tick == 320 && Clear == 0)
        {
            Prize boost = (Prize)((int)Prize.Rapid + Round % 3);
            Drops.Add(new(Room.BonusX, Room.BonusY, boost, boost switch
            {
                Prize.Rapid => 0xcd4,
                Prize.Range => 0xcd8,
                _ => 0xcdc
            })
            { Landed = true });
        }
        foreach (var item in Drops.ToArray())
        {
            item.Age++;
            if (!item.Landed)
            {
                if (item.Age < 26)
                {
                    if (item.X + item.DX is < Arena.Left or > Arena.Right) item.DX *= -1;
                    item.X += item.DX;
                }
                int old = item.Y;
                item.Y = Math.Max(Arena.Top, item.Y + (item.Age < 12 ? -2 : item.Age < 20 ? 0 : 2));
                if (item.Y > old && Land(item.X, old, ref item.Y, 4)) item.Landed = true;
                if (item.Y > Height)
                {
                    item.Y = Arena.Top;
                    item.X = item.X < 128 ? 56 : 200;
                }
            }
            var h = Heroes.FirstOrDefault(h => h.Active && Near(h.X, h.Y, item.X, item.Y, 13));
            if (h != null && item.Age >= 15)
            {
                bool power = item.Kind >= Prize.Rapid;
                int value = item.Kind == Prize.Fruit ? 700 : power ? 100 : 2000;
                Award(h, value);
                if (power) { h.Power = item.Kind; h.Boost = 900; }
                Notes.Add(new(item.X, item.Y, Tick, power ? item.Kind.ToString().ToUpperInvariant() : $"+{value}"));
                Sound?.Invoke(power ? Cue.Start : Cue.Collect);
                Drops.Remove(item);
            }
            else if (item.Age > 600) Drops.Remove(item);
        }
    }
}
