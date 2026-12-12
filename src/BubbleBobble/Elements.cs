namespace BubbleBobble;

sealed class Effect(Element kind, int x, int y, int direction, Hero owner)
{
    public readonly Hero Owner = owner;
    public readonly Element Kind = kind;
    public int X = x, Y = y, Direction = direction, Age, Spread;
    public Shelf? Surface;
    public Hero? Rider;
}

sealed partial class Game
{
    public readonly List<Effect> Effects = [];
    bool Riding(Hero h) => Effects.Any(f => f.Rider == h);

    void EffectTick()
    {
        foreach (var f in Effects.ToArray())
        {
            f.Age++;
            if (f.Kind == Element.Lightning)
            {
                f.X += f.Direction * 5;
                if (Boss is { Dangerous: true } boss && Near(f.X, f.Y, boss.X, boss.Y, 44))
                {
                    boss.Hits = Math.Min(SuperDrunk.Health, boss.Hits + 1);
                    boss.Flash = 6;
                    Effects.Remove(f);
                    continue;
                }
            }
            else if (f.Surface is not { } floor)
            {
                f.Y += 3;
                foreach (var s in Room.Shelves)
                {
                    if (!s.Supports(f.X, 0) || f.Y + 8 < s.Y || f.Y + 5 > s.Y) continue;
                    f.Y = s.Y - 8;
                    f.Surface = s;
                    if (s.X == 16) f.Direction = 1;
                    if (s.End == 240) f.Direction = -1;
                    break;
                }
            }
            else if (f.Kind == Element.Fire)
            {
                f.Spread = Math.Min(f.Spread + 2, 80);
            }
            else
            {
                f.X += f.Direction * 3;
                if (!floor.Supports(f.X, 0))
                {
                    f.Surface = null;
                    f.Direction *= -1;
                    f.Y++;
                }
            }
            foreach (var e in Enemies.ToArray())
            {
                if (e.Captive || e.Wait > 0 || Math.Abs(e.X - f.X) > f.Spread + 10 || Math.Abs(e.Y - f.Y) > 12) continue;
                if (f.Spread > 0 && f.Surface is { } s && !s.Supports(e.X)) continue;
                Defeat(f.Owner, e, e.X, e.Y, f.Kind switch
                {
                    Element.Fire => new Prize(0xca8, 7, 2000),
                    Element.Water => new Prize(0xc9c, 10, 2000),
                    _ => new Prize(0xca4, 7, 2000)
                });
            }
            if (f.Kind == Element.Water && f.Rider == null)
                f.Rider = Heroes.FirstOrDefault(h => h.Active && !Riding(h) && Near(f.X, f.Y, h.X, h.Y, 12));
            if (f.Rider is { } rider)
            {
                rider.X = Math.Clamp(f.X, Arena.Left, Arena.Right);
                rider.Y = Math.Clamp(f.Y, Arena.Top, Arena.Ground);
                rider.Air = rider.Falling = 0;
                rider.Shield = 40;
            }
            if (f.X is < Arena.Left or > Arena.Right || f.Y > Height || f.Age > 180)
                Effects.Remove(f);
        }
    }
}
