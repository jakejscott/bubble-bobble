namespace BubbleBobble;

[Flags]
enum Upgrade
{
    None = 0, Range = 1, Speed = 2, Rapid = 4, Shoes = 8,
    WalkRing = 16, JumpRing = 32, BubbleRing = 64,
    Candies = Range | Speed | Rapid, Rings = WalkRing | JumpRing | BubbleRing
}

enum Special { None, Clock, Bomb, Umbrella3, Umbrella5, Umbrella7 }

readonly record struct Prize(int Art, int Palette, int Points, Upgrade Power = Upgrade.None,
    Special Effect = Special.None, int LetterBonus = -1)
{
    public bool IsUpgrade => Power != Upgrade.None || Effect != Special.None || LetterBonus >= 0;
}

static class Prizes
{
    // The chain index selects the prize. The enemy slot only controls its flight.
    public static readonly Prize[] Fruit =
    [
        new(0xf90,9,500), new(0xf88,9,1000), new(0xf8c,9,2000), new(0xf98,9,3000),
        new(0xc94,9,4000), new(0xc98,9,5000), new(0xc9c,10,6000)
    ];

    public static readonly Prize[] Upgrades =
    [
        new(0xd80,10,100,Upgrade.Range), new(0xd54,9,100,Upgrade.Speed),
        new(0xd58,9,100,Upgrade.Rapid), new(0xd5c,9,100,Upgrade.Shoes)
    ];

    // Bank 2 $B66C, entries 4–8, 15–17 and 24.
    public static readonly Prize Clock = new(0xd60, 9, 200, Effect: Special.Clock);
    public static readonly Prize Bomb = new(0xd64, 9, 200, Effect: Special.Bomb);
    public static readonly Prize[] Umbrellas =
    [
        new(0xd68, 9, 200, Effect: Special.Umbrella3),
        new(0xd6c, 9, 200, Effect: Special.Umbrella5),
        new(0xd84, 10, 200, Effect: Special.Umbrella7)
    ];
    public static readonly Prize WalkRing = new(0xd24, 10, 1000, Upgrade.WalkRing);
    public static readonly Prize JumpRing = new(0xd28, 10, 1000, Upgrade.JumpRing);
    public static readonly Prize BubbleRing = new(0xd2c, 10, 1000, Upgrade.BubbleRing);
    public static readonly Prize Lamp = new(0xd48, 10, 2000, Upgrade.Candies);
    public static readonly Prize Diamond = new(0xcac, 7, 10000);

    // $B66C entries 40 down to 35, in EXTEND order. The pickup selects
    // both the food from popped bubbles and a large prize at round clear.
    public static readonly (Prize Pickup, Prize Food, Prize Large)[] LetterBonuses =
    [
        (new(0xcd8, 7, 500, LetterBonus: 0), new(0xfe0, 10, 700), new(0x1a6c, 10, 10000)),
        (new(0xcd4, 7, 500, LetterBonus: 1), new(0xfdc, 10, 700), new(0x1a7c, 10, 10000)),
        (new(0xcdc, 7, 500, LetterBonus: 2), new(0xf88, 9, 700), new(0x18bc, 9, 20000)),
        (new(0xce0, 7, 500, LetterBonus: 3), new(0xf98, 9, 700), new(0x18ac, 9, 20000)),
        (new(0xdbc, 10, 500, LetterBonus: 4), new(0xcf0, 9, 700), new(0x189c, 9, 30000)),
        (new(0xdb8, 10, 500, LetterBonus: 5), new(0xfbc, 9, 700), new(0x188c, 9, 30000))
    ];

    // Timed food is ordered by value. Solo play uses the first 30 entries.
    public static readonly Prize[] Food =
    [
        new(0xfdc,10,650), new(0xfe0,10,700), new(0xf9c,9,750), new(0xfa0,9,800),
        new(0xfa4,9,850), new(0xfa8,9,900), new(0xfe4,10,950), new(0xfe8,10,1000),
        new(0xfac,9,1000), new(0xfb0,9,1000), new(0xfec,10,2000), new(0xfb4,9,2000),
        new(0xfb8,9,2000), new(0xfbc,9,2000), new(0xfc0,9,3000), new(0xfc4,9,3000),
        new(0xff0,10,3000), new(0xfc8,9,3000), new(0xfcc,9,4000), new(0xfd0,9,4000),
        new(0xfd4,9,4000), new(0xfd8,9,4000), new(0xf04,10,5000), new(0xf08,10,5000),
        new(0xcec,7,5000), new(0xf10,10,5000), new(0xf14,10,6000), new(0xf18,10,6000),
        new(0xdf0,10,6000), new(0xf20,10,7000), new(0xf24,10,7000), new(0xdc4,10,7000),
        new(0xf2c,10,8000), new(0xdc0,10,8000), new(0xf34,10,8000), new(0xf38,10,8000),
        new(0xf3c,10,9000), new(0xf40,10,9000), new(0xf44,10,10000), new(0xf48,10,10000)
    ];

    static readonly int[] SoloFood =
        [0xfb0, 0xfe8, 0xfb4, 0xfb8, 0xfbc, 0xfc0, 0xfd8, 0xfec, 0xfe4, 0xfe0];

    public static Prize? ClearFood(int round, Hero[] heroes)
    {
        // Certain rooms override the matching tens and hundreds digit rule.
        if (round == 0) return new(0xc84, 9, 700);
        if (round == 4) return new(0xf9c, 9, 700);
        if (round == 9) return new(0xc88, 9, 700);
        int first = heroes[0].Score / 10 % 100;
        if (heroes.Length == 2 && heroes.All(h => h.Lives > 0) && first == heroes[1].Score / 10 % 100)
            return new(0xf4c + first % 10 * 4, 9, 700);
        foreach (var h in heroes)
        {
            int digits = h.Score / 10 % 100;
            if (h.Lives == 0 || digits % 11 != 0) continue;
            int n = digits % 10;
            return new(SoloFood[n], n is 1 or >= 7 ? 10 : 9, 700);
        }
        return null;
    }
}

// Counts are shared by both players. At room entry the first eligible counter
// in arcade priority order is consumed, leaving the rest for future rooms.
sealed class RewardProgress
{
    public int Shots, Pops, Jumps, Distance, PreviousClearSeconds;
    public int Lightning, Fire, Water;
    public readonly int[] LetterPops = new int[6];
    int speed, rapid, range, clocks;
    int rank = 7, floor, streak;

    // The default cabinet starts at rank seven. $2310 raises the minimum
    // rank on consecutive clears. A lost life resets the streak.
    public void ClearRound()
    {
        streak++;
        if ((streak & 2) != 0) RaiseRank();
        floor = Math.Max(floor, streak switch { 5 => 8, 10 => 15, 15 => 20, 20 => 25, 30 => 30, _ => 0 });
        rank = Math.Max(rank, floor);
    }

    public void RaiseRank() => rank = Math.Min(30, rank + 1);

    public void LoseLife()
    {
        streak = 0;
        rank = Math.Max(floor, rank - 1);
    }

    public void Collect(Prize prize)
    {
        if ((prize.Power & Upgrade.Speed) != 0) speed++;
        if ((prize.Power & Upgrade.Rapid) != 0) rapid++;
        if ((prize.Power & Upgrade.Range) != 0) range++;
        if (prize.Effect == Special.Clock) clocks++;
    }

    public Prize? NextUpgrade()
    {
        // $8667 selects a difficulty column. Scan $B4F2 in descending item ID.
        for (int i = 0; i < LetterPops.Length; i++)
        {
            if (LetterPops[i] < 3) continue;
            LetterPops[i] = 0;
            return Prizes.LetterBonuses[i].Pickup;
        }
        int lampAt = rank switch { < 5 => 1, < 8 => 2, < 12 => 3, _ => 4 };
        int bombAt = rank switch { < 5 => 10, < 8 => 13, < 12 => 16, _ => 19 };
        if (clocks >= lampAt) { clocks = 0; return Prizes.Lamp; }
        if (range >= 3) { range = 0; return Prizes.BubbleRing; }
        if (rapid >= 3) { rapid = 0; return Prizes.JumpRing; }
        if (speed >= 3) { speed = 0; return Prizes.WalkRing; }
        if (Water >= 15)
        {
            int index = Water >= 25 ? 2 : Water >= 20 ? 1 : 0;
            Water = 0;
            return Prizes.Umbrellas[index];
        }
        if (Fire >= bombAt) { Fire = 0; return Prizes.Bomb; }
        if (Lightning >= 12) { Lightning = 0; return Prizes.Clock; }
        if (Distance >= 12 * 256) { Distance &= 255; return Prizes.Upgrades[3]; }
        if (Jumps >= 35) { Jumps = 0; return Prizes.Upgrades[2]; }
        if (Pops >= 35) { Pops = 0; return Prizes.Upgrades[1]; }
        if (Shots >= 35) { Shots = 0; return Prizes.Upgrades[0]; }
        return null;
    }
}
