namespace BubbleBobble;

sealed partial class Game
{
    // $F676 is a shared count. $FC7C cycles through the six positions once
    // per frame, including the two different E bubbles.
    int pendingLetters, letterPhase;
    public Hero? ExtendPlayer { get; private set; }
    public bool Extending => ExtendPlayer != null;
    public int ExtendTick { get; private set; }
    public const int ExtendStart = 212, ExtendDuration = 1202;

    void BeginExtend(Hero h)
    {
        ExtendPlayer = h;
        h.Letters = 0;
        progress.PreviousClearSeconds = RoundSeconds;
    }

    void StepExtend()
    {
        // $6EF7 rotates the six wall tiles seven times. The bonus then
        // plays its own animation and returns directly to the next room.
        ExtendTick++;
        if (ExtendTick is >= 324 and <= 534 && (ExtendTick - 324) % 42 == 0)
            Sound?.Invoke(Cue.Jump);
        if (ExtendTick == 890) GiveLife(ExtendPlayer!);
        if (ExtendTick < ExtendDuration) return;
        foreach (var h in Heroes)
            if (h.Down > 0) h.Lives--;
        progress.ClearRound();
        Load(Round + 1);
    }
}
