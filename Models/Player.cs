namespace FarkleOne.Models;

public enum PlayerType { Human, Computer }

public class Player
{
    public string Name { get; init; }
    public PlayerType Type { get; init; }
    public int TotalScore { get; set; } = 0;
    public bool IsOnBoard { get; set; } = false;

    public Player(string name, PlayerType type)
    {
        Name = name;
        Type = type;
    }
}
