namespace FarkleOne.Models;

public enum DieState
{
    InPlay,
    Kept,
    Scored,
    Farkled
}

public class Die
{
    public int Id { get; init; }
    public int Face { get; set; } = 1;
    public DieState State { get; set; } = DieState.InPlay;

    public bool IsSelected => State == DieState.Kept;
    public bool IsLocked => State == DieState.Scored;
    public bool IsRollable => State == DieState.InPlay;
}
