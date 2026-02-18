namespace FarkleOne.Models;

public record ScoringCombination(
    string Description,
    int Points,
    IReadOnlyList<int> DieIds
);

public class ScoringResult
{
    public List<ScoringCombination> Combinations { get; } = new();
    public int TotalPoints => Combinations.Sum(c => c.Points);
    public bool IsFarkle => TotalPoints == 0;
    public bool IsHotDice { get; set; } = false;

    public IEnumerable<int> ScoringDieIds =>
        Combinations.SelectMany(c => c.DieIds);
}
