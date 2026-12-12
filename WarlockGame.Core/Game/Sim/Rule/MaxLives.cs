namespace WarlockGame.Core.Game.Sim.Rule;

public class ForceStatus(int lives) {
    public int Lives = lives;
    public bool ChoosingPerk = false;
}

public struct LivesChanged {
    public int PlayerId { get; set; }
}