using FarkleOne.Models;

namespace FarkleOne.Engine;

public class GameEngine
{
    private readonly ScoringEngine _scoring = new();
    private readonly AiPlayer _ai;
    private readonly Random _rng = new();

    public GameState State { get; private set; } = null!;

    public event EventHandler<TurnState>? TurnStateChanged;
    public event EventHandler<ScoringResult>? RollScored;
    public event EventHandler<string>? MessageChanged;
    public event EventHandler<GameState>? GameOver;
    public event EventHandler<bool>? DiceRolling;

    public GameEngine()
    {
        _ai = new AiPlayer(_scoring);
    }

    public void StartNewGame(string humanName = "Player")
    {
        State = new GameState(humanName);
        State.Phase = GamePhase.InProgress;
        BeginHumanTurn();
    }

    // ── Human player actions ──────────────────────────────────────────────

    public ScoringResult RollDice()
    {
        var turn = State.CurrentTurn;
        turn.RollCount++;

        // Reset kept dice back to InPlay if we're re-rolling after keeping some
        // (kept dice get scored when ConfirmSelection is called, but here
        // we roll what remains InPlay)
        foreach (var die in turn.Dice.Where(d => d.State == DieState.InPlay))
            RollSingleDie(die);

        var rollResult = _scoring.EvaluateAll(turn.Dice.Where(d => d.State == DieState.InPlay).ToList());
        turn.LastRollResult = rollResult;

        if (rollResult.IsFarkle)
        {
            // Check if any non-locked dice exist at all
            bool hasScorable = turn.Dice.Any(d => d.State != DieState.Scored);
            if (!hasScorable || rollResult.IsFarkle)
            {
                HandleFarkle();
                return rollResult;
            }
        }

        // Mark which InPlay dice are non-scoring (can't be selected)
        var scoringIds = new HashSet<int>(rollResult.ScoringDieIds);
        foreach (var die in turn.Dice.Where(d => d.State == DieState.InPlay))
        {
            if (!scoringIds.Contains(die.Id))
                die.State = DieState.Farkled; // visual: grayed out, can't select
        }

        // Hot dice: all rolled dice scored (none were left as Farkled)
        int inPlayCount = turn.Dice.Count(d => d.State == DieState.InPlay || d.State == DieState.Farkled);
        rollResult.IsHotDice = inPlayCount > 0 && !turn.Dice.Any(d => d.State == DieState.Farkled);

        turn.IsHotDice = rollResult.IsHotDice;
        turn.Phase = TurnPhase.SelectingDice;

        FireMessage(rollResult.IsHotDice
            ? $"HOT DICE! All dice scored! Roll again with all 6! (+{rollResult.TotalPoints})"
            : $"Rolled! Select dice to keep. (+{rollResult.TotalPoints} available)");

        RollScored?.Invoke(this, rollResult);
        TurnStateChanged?.Invoke(this, turn);
        return rollResult;
    }

    public void ToggleDieSelection(int dieId)
    {
        var turn = State.CurrentTurn;
        if (turn.Phase != TurnPhase.SelectingDice) return;

        var die = turn.Dice.FirstOrDefault(d => d.Id == dieId);
        if (die == null) return;

        // Only allow toggling dice that scored in this roll
        var scoringIds = new HashSet<int>(turn.LastRollResult?.ScoringDieIds ?? Enumerable.Empty<int>());
        if (!scoringIds.Contains(dieId)) return;

        die.State = die.State == DieState.Kept ? DieState.InPlay : DieState.Kept;
        TurnStateChanged?.Invoke(this, turn);
    }

    public bool ConfirmSelection()
    {
        var turn = State.CurrentTurn;
        if (turn.Phase != TurnPhase.SelectingDice) return false;

        var kept = turn.Dice.Where(d => d.State == DieState.Kept).ToList();
        if (!kept.Any())
        {
            FireMessage("You must keep at least one scoring die!");
            return false;
        }

        // Validate kept dice actually score
        var keptResult = _scoring.EvaluateSelected(turn.Dice);
        if (keptResult.IsFarkle)
        {
            FireMessage("Selected dice don't score! Pick scoring dice.");
            return false;
        }

        // Lock kept dice as Scored
        foreach (var die in kept)
            die.State = DieState.Scored;

        turn.AccumulatedTurnPoints += keptResult.TotalPoints;

        // Hot dice: if all 6 are now scored, reset all to InPlay
        if (turn.Dice.All(d => d.State == DieState.Scored))
        {
            foreach (var die in turn.Dice)
                die.State = DieState.InPlay;
            FireMessage($"HOT DICE! All 6 scored! Roll all 6 again! Turn total: {turn.AccumulatedTurnPoints}");
        }
        else
        {
            // Reset farkled dice back to visible-but-unrollable state (they just sit)
            // Actually just leave them - we need to reset farkled to InPlay for next roll? No.
            // Farkled dice from THIS roll should not be rollable next roll either.
            // We keep them as Farkled (grey) until the turn ends.
        }

        turn.Phase = TurnPhase.AwaitingDecision;
        FireMessage($"Banked: {keptResult.TotalPoints} pts. Turn total: {turn.AccumulatedTurnPoints}. Roll again or bank?");

        TurnStateChanged?.Invoke(this, turn);
        return true;
    }

    public bool BankPoints()
    {
        var turn = State.CurrentTurn;
        if (turn.Phase != TurnPhase.AwaitingDecision) return false;

        var player = turn.CurrentPlayer;

        player.TotalScore += turn.AccumulatedTurnPoints;

        FireMessage($"{player.Name} banked {turn.AccumulatedTurnPoints} pts! Total: {player.TotalScore}");

        // CheckWinCondition handles SwitchTurn internally when needed
        CheckWinCondition();
        return true;
    }

    public void ReRoll()
    {
        var turn = State.CurrentTurn;
        if (turn.Phase != TurnPhase.AwaitingDecision) return;

        // Reset farkled dice to InPlay for the next roll
        foreach (var die in turn.Dice.Where(d => d.State == DieState.Farkled))
            die.State = DieState.InPlay;

        turn.Phase = TurnPhase.AwaitingRoll;
        TurnStateChanged?.Invoke(this, turn);
    }

    // ── Capability checks ─────────────────────────────────────────────────

    public bool CanRoll() =>
        State?.Phase == GamePhase.InProgress &&
        State.CurrentTurn?.CurrentPlayer?.Type == PlayerType.Human &&
        (State.CurrentTurn.Phase == TurnPhase.AwaitingRoll ||
         State.CurrentTurn.Phase == TurnPhase.AwaitingDecision);

    public bool CanBank() =>
        State?.Phase == GamePhase.InProgress &&
        State.CurrentTurn?.CurrentPlayer?.Type == PlayerType.Human &&
        State.CurrentTurn.Phase == TurnPhase.AwaitingDecision &&
        State.CurrentTurn.AccumulatedTurnPoints > 0;

    public bool CanConfirmSelection() =>
        State?.Phase == GamePhase.InProgress &&
        State.CurrentTurn?.CurrentPlayer?.Type == PlayerType.Human &&
        State.CurrentTurn.Phase == TurnPhase.SelectingDice &&
        State.CurrentTurn.Dice.Any(d => d.State == DieState.Kept);

    // ── AI turn ───────────────────────────────────────────────────────────

    public async Task ExecuteAiTurnAsync(CancellationToken ct = default)
    {
        var turn = State.CurrentTurn;
        turn.Phase = TurnPhase.AiTurn;
        TurnStateChanged?.Invoke(this, turn);

        FireMessage("Computer is thinking...");

        while (!ct.IsCancellationRequested)
        {
            // Delay to simulate thinking
            await Task.Delay(_ai.ThinkingDelay, ct);
            if (ct.IsCancellationRequested) return;

            // Roll all InPlay dice
            DiceRolling?.Invoke(this, true);
            await Task.Delay(900, ct); // animation time
            if (ct.IsCancellationRequested) return;

            foreach (var die in turn.Dice.Where(d => d.State == DieState.InPlay))
                RollSingleDie(die);

            var rollResult = _scoring.EvaluateAll(
                turn.Dice.Where(d => d.State == DieState.InPlay).ToList());
            turn.LastRollResult = rollResult;

            DiceRolling?.Invoke(this, false);
            RollScored?.Invoke(this, rollResult);
            TurnStateChanged?.Invoke(this, turn);

            if (rollResult.IsFarkle)
            {
                FireMessage("Computer FARKLED! No points this turn.");
                await Task.Delay(1200, ct);
                HandleFarkle();
                return;
            }

            // Mark non-scoring dice
            var scoringIds = new HashSet<int>(rollResult.ScoringDieIds);
            foreach (var die in turn.Dice.Where(d => d.State == DieState.InPlay))
            {
                if (!scoringIds.Contains(die.Id))
                    die.State = DieState.Farkled;
                else
                    die.State = DieState.Kept;
            }

            TurnStateChanged?.Invoke(this, turn);
            await Task.Delay(800, ct);
            if (ct.IsCancellationRequested) return;

            var (keepIds, decision) = _ai.MakeDecision(turn, State);

            // Lock kept dice
            foreach (var die in turn.Dice.Where(d => keepIds.Contains(d.Id)))
                die.State = DieState.Scored;

            turn.AccumulatedTurnPoints += rollResult.TotalPoints;

            // Hot dice: reset all if all scored
            if (turn.Dice.All(d => d.State == DieState.Scored))
            {
                foreach (var die in turn.Dice)
                    die.State = DieState.InPlay;
                FireMessage($"Computer HOT DICE! Rolling all 6 again! Turn: {turn.AccumulatedTurnPoints}");
                TurnStateChanged?.Invoke(this, turn);
                await Task.Delay(1000, ct);
                continue;
            }

            TurnStateChanged?.Invoke(this, turn);

            if (decision == AiDecision.Bank)
            {
                var player = turn.CurrentPlayer;
                player.TotalScore += turn.AccumulatedTurnPoints;
                FireMessage($"Computer banks {turn.AccumulatedTurnPoints} pts! Total: {player.TotalScore}");
                TurnStateChanged?.Invoke(this, turn);

                await Task.Delay(1500, ct);
                if (ct.IsCancellationRequested) return;

                CheckWinCondition();
                return;
            }
            else
            {
                FireMessage($"Computer rolls again... (Turn: {turn.AccumulatedTurnPoints} pts)");
                // Reset farkled dice for next roll
                foreach (var die in turn.Dice.Where(d => d.State == DieState.Farkled))
                    die.State = DieState.InPlay;
                await Task.Delay(800, ct);
            }
        }
    }

    // ── Internal helpers ──────────────────────────────────────────────────

    private void RollSingleDie(Die die)
    {
        die.Face = _rng.Next(1, 7);
    }

    private void HandleFarkle()
    {
        var turn = State.CurrentTurn;
        var player = turn.CurrentPlayer;
        int lost = turn.AccumulatedTurnPoints;

        if (player.Type == PlayerType.Human)
            FireMessage($"FARKLE! You lose {lost} accumulated points. Computer's turn.");
        else
            FireMessage($"Computer FARKLED! Loses {lost} points. Your turn.");

        SwitchTurn();
    }

    private void CheckWinCondition()
    {
        var player = State.CurrentTurn.CurrentPlayer;

        if (player.TotalScore >= State.WinThreshold)
        {
            if (State.Phase == GamePhase.FinalRound)
            {
                // The player who triggered FinalRound was human; now computer finished its last turn
                var human = State.HumanPlayer;
                var computer = State.ComputerPlayer;
                State.Winner = computer.TotalScore > human.TotalScore ? computer : human;
                State.Phase = GamePhase.GameOver;
                GameOver?.Invoke(this, State);
                return; // no switch, game is over
            }

            if (player.Type == PlayerType.Human)
            {
                State.Phase = GamePhase.FinalRound;
                FireMessage($"You reached {player.TotalScore}! Computer gets one last turn!");
                SwitchTurn();
                return;
            }
            else
            {
                // Computer hit threshold first (human hasn't yet)
                var human = State.HumanPlayer;
                var computer = State.ComputerPlayer;
                State.Winner = computer.TotalScore > human.TotalScore ? computer : human;
                State.Phase = GamePhase.GameOver;
                GameOver?.Invoke(this, State);
                return;
            }
        }

        // No win yet — normal turn switch
        SwitchTurn();
    }

    private void SwitchTurn()
    {
        var currentPlayer = State.CurrentTurn.CurrentPlayer;
        var nextPlayer = currentPlayer == State.HumanPlayer
            ? State.ComputerPlayer
            : State.HumanPlayer;

        BeginTurn(nextPlayer);
    }

    private void BeginHumanTurn()
    {
        BeginTurn(State.HumanPlayer);
    }

    private void BeginTurn(Player player)
    {
        var turn = new TurnState { CurrentPlayer = player };

        // Initialize 6 dice
        for (int i = 0; i < 6; i++)
            turn.Dice.Add(new Die { Id = i, Face = i + 1 });

        State.CurrentTurn = turn;
        turn.Phase = player.Type == PlayerType.Computer ? TurnPhase.AiTurn : TurnPhase.AwaitingRoll;

        FireMessage(player.Type == PlayerType.Human
            ? "Your turn! Click ROLL DICE to begin."
            : "Computer's turn...");

        TurnStateChanged?.Invoke(this, turn);
    }

    private void FireMessage(string msg)
    {
        MessageChanged?.Invoke(this, msg);
    }
}
