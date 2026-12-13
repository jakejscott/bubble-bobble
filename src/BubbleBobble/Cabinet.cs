namespace BubbleBobble;

sealed partial class Game
{
    public int Credits { get; private set; }
    public int UiTick { get; private set; }
    public int RecordRound { get; private set; } = 32;
    int players;
    public bool CanJoin => Scene == Scene.Playing && !Descending && !Warping && !Extending && Heroes.Length == 1 &&
        Clear == 0;

    public void Coin()
    {
        if (Credits == 99) return;
        Credits++;
        Sound?.Invoke(Cue.Start);
    }

    public void Start(int count)
    {
        if (CanJoin && count == 2)
        {
            if (Credits > 0) Credits--;
            Hero second = new(1);
            second.Spawn(100);
            if (Boss != null) second.Powers = Upgrade.Speed | Upgrade.Rapid | Upgrade.Shoes;
            Heroes = [Heroes[0], second];
            return;
        }
        if (Scene != Scene.Title || count is < 1 or > 2 || Credits == 1 && count == 2) return;
        // The start keys also work as shortcuts on a keyboard without coin keys.
        Credits = Math.Max(0, Credits - count);
        players = count;
        Campaign = Campaign.Arcade;
        UiTick = 0;
        Scene = Scene.Select;
    }

    public void SelectMode(bool super)
    {
        if (Scene == Scene.Select) Campaign = super ? Campaign.Super : Campaign.Arcade;
    }

    public void Confirm()
    {
        switch (Scene)
        {
            case Scene.Select:
                UiTick = 0;
                Scene = Scene.Story;
                break;
            case Scene.Story:
                Begin(players, campaign: Campaign);
                break;
            case Scene.Paused:
                Pause();
                break;
            case Scene.Won:
            case Scene.Lost:
                Title();
                break;
        }
    }

    public void AdvanceScreen()
    {
        if (Scene is Scene.Playing or Scene.Paused) return;
        UiTick++;
        if (Scene == Scene.Story && UiTick >= 580) Confirm();
        if (Scene is Scene.Lost or Scene.Won)
        {
            RecordRound = Math.Max(RecordRound, Round + 1);
            int duration = Scene == Scene.Won ? 1020 : 440;
            if (UiTick >= duration) Title();
        }
    }
}
