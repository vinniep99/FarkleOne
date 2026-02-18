namespace FarkleOne.Models;

public enum GamePhase
{
    NotStarted,
    InProgress,
    FinalRound,
    GameOver
}

public class GameState
{
    public Player HumanPlayer { get; init; }
    public Player ComputerPlayer { get; init; }
    public int WinThreshold { get; init; } = 10_000;
    public int GetOnBoardThreshold { get; init; } = 500;
    public GamePhase Phase { get; set; } = GamePhase.NotStarted;
    public Player? Winner { get; set; }
    public TurnState CurrentTurn { get; set; } = null!;

    public GameState(string humanName)
    {
        HumanPlayer = new Player(humanName, PlayerType.Human);
        ComputerPlayer = new Player("Computer", PlayerType.Computer);
    }
}
