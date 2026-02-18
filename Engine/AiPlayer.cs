using FarkleOne.Models;

namespace FarkleOne.Engine;

public enum AiDecision { RollAgain, Bank }

public class AiPlayer
{
    private readonly ScoringEngine _scoring;
    private static readonly Random _rng = new();

    public AiPlayer(ScoringEngine scoring)
    {
        _scoring = scoring;
    }

    public TimeSpan ThinkingDelay => TimeSpan.FromMilliseconds(500 + _rng.Next(0, 600));

    /// <summary>
    /// Returns which die IDs to keep and whether to bank or roll again.
    /// The AI always keeps all scoring dice from the current roll.
    /// </summary>
    public (List<int> diceIdsToKeep, AiDecision decision) MakeDecision(
        TurnState turn, GameState gameState)
    {
        var rollResult = turn.LastRollResult;
        if (rollResult == null || rollResult.IsFarkle)
            return (new List<int>(), AiDecision.Bank);

        // Keep all scoring dice
        var keepIds = rollResult.ScoringDieIds.ToList();

        // Count dice that are still rollable after keeping
        int keptCount = keepIds.Count;
        int totalInPlay = turn.Dice.Count(d => d.State == DieState.InPlay);
        int remainingAfterKeep = totalInPlay - keptCount;

        // If hot dice (all scored), we get to roll all 6 again
        if (rollResult.IsHotDice)
            remainingAfterKeep = 6;

        int projectedPoints = turn.AccumulatedTurnPoints + rollResult.TotalPoints;
        bool humanNearWin = gameState.HumanPlayer.TotalScore >= 8000;

        var decision = DecideRollOrBank(
            projectedPoints,
            remainingAfterKeep,
            humanNearWin);

        return (keepIds, decision);
    }

    private AiDecision DecideRollOrBank(
        int projectedPoints,
        int remainingDice,
        bool humanNearWin)
    {
        // If human is about to win, be very aggressive
        if (humanNearWin)
        {
            if (projectedPoints >= 2000 || remainingDice <= 1)
                return AiDecision.Bank;
            return AiDecision.RollAgain;
        }

        // With many dice remaining, odds of scoring are good
        if (remainingDice >= 5)
            return AiDecision.RollAgain;

        // Have a solid score, bank it
        if (projectedPoints >= 1000)
            return AiDecision.Bank;

        // Too few dice remaining - high farkle risk
        if (remainingDice <= 2)
            return AiDecision.Bank;

        // Default: roll again if we have a decent number of dice
        return AiDecision.RollAgain;
    }
}
