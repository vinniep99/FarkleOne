using FarkleOne.Models;

namespace FarkleOne.Engine;

public class ScoringEngine
{
    // Evaluate all dice to check for farkle / hot dice
    public ScoringResult EvaluateAll(IReadOnlyList<Die> dice)
    {
        return Evaluate(dice);
    }

    // Evaluate only kept/selected dice
    public ScoringResult EvaluateSelected(IReadOnlyList<Die> dice)
    {
        var kept = dice.Where(d => d.State == DieState.Kept).ToList();
        return Evaluate(kept);
    }

    public bool HasAnyScore(IReadOnlyList<Die> dice)
    {
        return Evaluate(dice).TotalPoints > 0;
    }

    private ScoringResult Evaluate(IReadOnlyList<Die> dice)
    {
        var result = new ScoringResult();
        if (!dice.Any()) return result;

        var ids = dice.Select(d => d.Id).ToList();
        int[] counts = GetFaceCounts(dice);

        // Check full-set combinations first (requires all 6 dice of the same roll)
        if (dice.Count == 6)
        {
            // Straight: one of each face
            if (TryStraight(counts, ids, result)) goto Done;

            // Two triplets
            if (TryTwoTriplets(counts, ids, result)) goto Done;

            // Four-of-a-kind + pair
            if (TryFourPlusOnePair(counts, ids, result)) goto Done;

            // Three pairs
            if (TryThreePairs(counts, ids, result)) goto Done;
        }

        // N-of-a-kind (handles 3,4,5,6 of same face)
        AddNofAKind(counts, ids, dice, result);

        // Remaining singles of 1 and 5
        AddSingles(counts, ids, dice, result);

        Done:
        result.IsHotDice = dice.Count == 6 && result.ScoringDieIds.Count() == 6;
        return result;
    }

    private static int[] GetFaceCounts(IReadOnlyList<Die> dice)
    {
        var counts = new int[7]; // index 1-6
        foreach (var d in dice)
            counts[d.Face]++;
        return counts;
    }

    private static bool TryStraight(int[] counts, List<int> ids, ScoringResult result)
    {
        // 1-2-3-4-5-6, each exactly once
        for (int f = 1; f <= 6; f++)
            if (counts[f] != 1) return false;

        result.Combinations.Add(new ScoringCombination("Straight 1-6", 1500, ids));
        return true;
    }

    private static bool TryTwoTriplets(int[] counts, List<int> ids, ScoringResult result)
    {
        var triplets = new List<int>();
        for (int f = 1; f <= 6; f++)
            if (counts[f] == 3) triplets.Add(f);

        if (triplets.Count != 2) return false;

        result.Combinations.Add(new ScoringCombination("Two Triplets", 2500, ids));
        return true;
    }

    private static bool TryFourPlusOnePair(int[] counts, List<int> ids, ScoringResult result)
    {
        int fourFace = 0, pairFace = 0;
        for (int f = 1; f <= 6; f++)
        {
            if (counts[f] == 4) fourFace = f;
            else if (counts[f] == 2) pairFace = f;
        }

        if (fourFace == 0 || pairFace == 0) return false;

        result.Combinations.Add(new ScoringCombination($"Four {fourFace}s + Pair", 1500, ids));
        return true;
    }

    private static bool TryThreePairs(int[] counts, List<int> ids, ScoringResult result)
    {
        int pairs = 0;
        for (int f = 1; f <= 6; f++)
            if (counts[f] == 2) pairs++;

        if (pairs != 3) return false;

        result.Combinations.Add(new ScoringCombination("Three Pairs", 750, ids));
        return true;
    }

    private static void AddNofAKind(int[] counts, List<int> allIds, IReadOnlyList<Die> dice, ScoringResult result)
    {
        // Track which die IDs have been used by full-set combos already
        var usedIds = new HashSet<int>(result.ScoringDieIds);

        for (int face = 1; face <= 6; face++)
        {
            int count = counts[face];
            if (count < 3) continue;

            // Get die IDs for this face that aren't already used
            var faceIds = dice
                .Where(d => d.Face == face && !usedIds.Contains(d.Id))
                .Select(d => d.Id)
                .ToList();

            if (faceIds.Count < 3) continue;

            int baseScore = face == 1 ? 1000 : face * 100;

            // Handle counts 3,4,5,6
            if (count >= 6)
            {
                var used = faceIds.Take(6).ToList();
                result.Combinations.Add(new ScoringCombination(
                    $"Six {face}s", baseScore * 8, used));
                used.ForEach(id => usedIds.Add(id));
            }
            else if (count >= 5)
            {
                var used = faceIds.Take(5).ToList();
                result.Combinations.Add(new ScoringCombination(
                    $"Five {face}s", baseScore * 4, used));
                used.ForEach(id => usedIds.Add(id));
                // remaining 1 die of this face may be a single (handled in AddSingles)
            }
            else if (count >= 4)
            {
                var used = faceIds.Take(4).ToList();
                result.Combinations.Add(new ScoringCombination(
                    $"Four {face}s", baseScore * 2, used));
                used.ForEach(id => usedIds.Add(id));
            }
            else // count == 3
            {
                var used = faceIds.Take(3).ToList();
                result.Combinations.Add(new ScoringCombination(
                    $"Three {face}s", baseScore, used));
                used.ForEach(id => usedIds.Add(id));
            }
        }
    }

    private static void AddSingles(int[] counts, List<int> allIds, IReadOnlyList<Die> dice, ScoringResult result)
    {
        var usedIds = new HashSet<int>(result.ScoringDieIds);

        // Singles of 1
        foreach (var d in dice.Where(d => d.Face == 1 && !usedIds.Contains(d.Id)))
        {
            result.Combinations.Add(new ScoringCombination("Single 1", 100, new[] { d.Id }));
            usedIds.Add(d.Id);
        }

        // Singles of 5
        foreach (var d in dice.Where(d => d.Face == 5 && !usedIds.Contains(d.Id)))
        {
            result.Combinations.Add(new ScoringCombination("Single 5", 50, new[] { d.Id }));
            usedIds.Add(d.Id);
        }
    }
}
