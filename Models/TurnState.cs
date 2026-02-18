namespace FarkleOne.Models;

public enum TurnPhase
{
    AwaitingRoll,
    SelectingDice,
    AwaitingDecision,
    TurnComplete,
    AiTurn
}

public class TurnState
{
    public Player CurrentPlayer { get; set; } = null!;
    public List<Die> Dice { get; } = new();
    public int AccumulatedTurnPoints { get; set; } = 0;
    public int RollCount { get; set; } = 0;
    public TurnPhase Phase { get; set; } = TurnPhase.AwaitingRoll;
    public bool IsHotDice { get; set; } = false;
    public ScoringResult? LastRollResult { get; set; }
}
