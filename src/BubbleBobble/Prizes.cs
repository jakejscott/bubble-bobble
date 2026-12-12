namespace BubbleBobble;

[Flags]
enum Upgrade { None = 0, Range = 1, Speed = 2, Rapid = 4, Shoes = 8 }

readonly record struct Prize(int Art, int Palette, int Points, Upgrade Power = Upgrade.None);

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

    public Prize? NextUpgrade()
    {
        if (Distance >= 12 * 256) { Distance &= 255; return Prizes.Upgrades[3]; }
        if (Jumps >= 35) { Jumps = 0; return Prizes.Upgrades[2]; }
        if (Pops >= 35) { Pops = 0; return Prizes.Upgrades[1]; }
        if (Shots >= 35) { Shots = 0; return Prizes.Upgrades[0]; }
        return null;
    }
}
