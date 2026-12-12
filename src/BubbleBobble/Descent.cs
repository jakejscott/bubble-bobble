namespace BubbleBobble;

sealed partial class Game
{
    public const int RoomStride = 256;
    const int ScrollTicks = RoomStride / 2, ReleaseTicks = 15;
    const int HoverY = Arena.Ground - 8;
    int releaseAt;

    public int DescentTick { get; private set; } = -1;
    public bool Descending => DescentTick >= 0;
    public int Scroll => Math.Clamp(DescentTick * 2, 0, RoomStride);
    public int ReleaseAge => DescentTick - releaseAt;

    void BeginDescent()
    {
        DescentTick = 0;
        releaseAt = ScrollTicks;
        foreach (var h in Heroes)
        {
            if (!h.Active) continue;
            // The two axes travel independently, two pixels every other tick.
            int distance = Math.Max(Math.Abs(h.StartX - h.X), Math.Abs(HoverY - h.Y));
            int travel = (distance + 1) / 2 * 2;
            releaseAt = Math.Max(releaseAt, travel + 4);
        }
    }

    void StepDescent()
    {
        DescentTick++;
        // The incoming enemies drop into place while the boards scroll.
        foreach (var e in Enemies)
            if (e.Entering) MoveEnemy(e);

        if (ReleaseAge >= ReleaseTicks)
        {
            foreach (var h in Heroes)
                if (h.Active) h.Spawn(0);
            DescentTick = -1;
            return;
        }

        foreach (var h in Heroes)
        {
            if (!h.Active) continue;
            if (ReleaseAge >= 10)
                h.Y = Approach(h.Y, Arena.Ground);
            else if (DescentTick >= 3 && DescentTick % 2 == 1)
            {
                h.X = Approach(h.X, h.StartX);
                h.Y = Approach(h.Y, HoverY);
            }
        }
    }

    static int Approach(int value, int target) => value + Math.Clamp(target - value, -2, 2);
}
