namespace BubbleBobble;

enum Ending { Solo, Together, Reunion }

sealed class SuperDrunk
{
    public const int Health = 80;
    public int X = 128, Y = 128, DX = 1, DY = -1;
    public int Hits, Trapped, Flash, Intro = 120, VolleyIn = 120;
    public bool Enraged;
    public bool Dangerous => Intro == 0 && Trapped == 0;
    public readonly bool[] Potions = [true, true];
    public static int PotionX(int index) => index == 0 ? 56 : 200;
}

sealed partial class Game
{
    public SuperDrunk? Boss { get; private set; }
    public Ending Outcome => Heroes.Count(h => h.Lives > 0) < 2 ? Ending.Solo :
        Campaign == Campaign.Super ? Ending.Reunion : Ending.Together;

    void AdvanceBoss()
    {
        var boss = Boss!;
        if (boss.Flash > 0) boss.Flash--;
        if (boss.Intro > 0) { boss.Intro--; return; }
        if (boss.Trapped > 0)
        {
            var winner = Heroes.FirstOrDefault(h => h.Active && Near(h.X, h.Y, boss.X, boss.Y, 39));
            if (winner != null)
            {
                Award(winner, 100000);
                Bursts.Add(new(boss.X, boss.Y, Tick, false));
                Notes.Add(new(boss.X, boss.Y, Tick, winner.Id, 100000, true));
                Boss = null;
                Sound?.Invoke(Cue.Chain);
            }
            else if (--boss.Trapped == 0)
            {
                boss.Hits = 0;
                boss.Enraged = true;
            }
            return;
        }

        foreach (var h in Heroes)
        {
            if (!h.Active || h.Thunder) continue;
            for (int i = 0; i < 2; i++)
            {
                if (!boss.Potions[i] || !Near(h.X, h.Y, SuperDrunk.PotionX(i), 104, 14)) continue;
                h.Thunder = true;
                boss.Potions[i] = false;
                Sound?.Invoke(Cue.Upgrade);
                break;
            }
        }

        int speed = boss.Enraged ? 3 : 1;
        boss.X = Math.Clamp(boss.X + speed * boss.DX, 44, 208);
        boss.Y = Math.Clamp(boss.Y + speed * boss.DY, 72, 200);
        if (boss.X is 44 or 208) boss.DX *= -1;
        if (boss.Y is 72 or 200) boss.DY *= -1;
        if (boss.Hits >= SuperDrunk.Health && Math.Abs(boss.X - 128) <= 3)
        {
            boss.Trapped = 360;
            Shots.Clear();
            Sound?.Invoke(Cue.Bonus);
            return;
        }
        if (--boss.VolleyIn > 0) return;
        boss.VolleyIn = boss.Enraged ? 90 : 168;
        int vertical = Heroes.First(h => h.Lives > 0).Y > 128 ? 1 : -1;
        foreach (var (dx, dy) in VolleyDirections)
            Shots.Add(new(Missile.Volley, boss.X + boss.DX * 24, boss.Y + 8, boss.DX * dx, vertical * dy));
        Sound?.Invoke(Cue.Volley);
    }

    static readonly (int X, int Y)[] VolleyDirections =
        [(0,30), (11,28), (21,21), (28,11), (30,0), (28,-11), (21,-21), (11,-28)];

    void ResetThunder(Hero h)
    {
        if (Boss == null) return;
        if (h.Thunder) Boss.Potions[Boss.Potions[0] ? 1 : 0] = true;
        h.Thunder = false;
    }
}
