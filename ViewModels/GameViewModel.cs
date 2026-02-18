using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using FarkleOne.Animations;
using FarkleOne.Engine;
using FarkleOne.Models;

namespace FarkleOne.ViewModels;

public class GameViewModel : BaseViewModel
{
    private readonly GameEngine _engine = new();
    private CancellationTokenSource? _aiCts;
    private bool _isAnimating;
    private bool _isAiTurn;
    private bool _aiTurnRunning;
    private string _statusMessage = "Welcome to Farkle! Click NEW GAME to start.";
    private int _turnPoints;

    public ObservableCollection<DieViewModel> Dice { get; } = new();
    public PlayerViewModel HumanPlayer { get; private set; } = null!;
    public PlayerViewModel ComputerPlayer { get; private set; } = null!;

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    public int TurnPoints
    {
        get => _turnPoints;
        set => SetField(ref _turnPoints, value);
    }

    public bool IsAnimating
    {
        get => _isAnimating;
        set { SetField(ref _isAnimating, value); RefreshCommands(); }
    }

    public bool IsAiTurn
    {
        get => _isAiTurn;
        set { SetField(ref _isAiTurn, value); RefreshCommands(); }
    }

    public bool CanRollBtn => _engine.CanRoll() && !IsAnimating && !IsAiTurn;
    public bool CanBankBtn => _engine.CanBank() && !IsAnimating && !IsAiTurn;
    public bool CanConfirmBtn => _engine.CanConfirmSelection() && !IsAnimating && !IsAiTurn;

    public ICommand RollCommand { get; }
    public ICommand BankCommand { get; }
    public ICommand ConfirmSelectionCommand { get; }
    public ICommand NewGameCommand { get; }
    public ICommand ToggleDieCommand { get; }

    public GameViewModel()
    {
        RollCommand = new RelayCommand(OnRoll, () => CanRollBtn);
        BankCommand = new RelayCommand(OnBank, () => CanBankBtn);
        ConfirmSelectionCommand = new RelayCommand(OnConfirm, () => CanConfirmBtn);
        NewGameCommand = new RelayCommand(OnNewGame);
        ToggleDieCommand = new RelayCommand<int>(OnToggleDie);

        _engine.TurnStateChanged += OnTurnStateChanged;
        _engine.RollScored += OnRollScored;
        _engine.MessageChanged += OnMessageChanged;
        _engine.GameOver += OnGameOver;
        _engine.DiceRolling += OnDiceRolling;

        // Initialize dice ViewModels
        for (int i = 0; i < 6; i++)
            Dice.Add(new DieViewModel(new Die { Id = i }));

        OnNewGame();
    }

    // ── Command handlers ──────────────────────────────────────────────────

    private async void OnRoll()
    {
        if (!_engine.CanRoll() || IsAnimating || IsAiTurn) return;

        // If in AwaitingDecision, switch back to AwaitingRoll first
        if (_engine.State.CurrentTurn.Phase == TurnPhase.AwaitingDecision)
            _engine.ReRoll();

        IsAnimating = true;

        // Animate rolling dice (those in InPlay state)
        var rollingDice = Dice.Where(d => !d.IsLocked && !d.IsFarkled).ToList();
        var animTask = DiceAnimationHelper.AnimateRollAsync(rollingDice);

        // Do actual roll in engine
        await Task.Delay(100); // brief moment before engine processes
        var result = _engine.RollDice();

        // Wait for animation to finish
        await animTask;

        // Sync all dice to their new states
        SyncDiceFromModel(_engine.State.CurrentTurn.Dice);

        IsAnimating = false;
        RefreshCommands();
    }

    private void OnBank()
    {
        if (!_engine.CanBank()) return;
        _engine.BankPoints();
        RefreshCommands();
    }

    private void OnConfirm()
    {
        if (!_engine.CanConfirmSelection()) return;
        _engine.ConfirmSelection();
        RefreshCommands();
    }

    private void OnNewGame()
    {
        // Cancel any in-progress AI turn
        _aiCts?.Cancel();
        _aiCts = new CancellationTokenSource();

        IsAiTurn = false;
        IsAnimating = false;
        TurnPoints = 0;
        _aiTurnRunning = false;

        _engine.StartNewGame("Player");

        // Sync player view models
        HumanPlayer = new PlayerViewModel(_engine.State.HumanPlayer);
        ComputerPlayer = new PlayerViewModel(_engine.State.ComputerPlayer);

        OnPropertyChanged(nameof(HumanPlayer));
        OnPropertyChanged(nameof(ComputerPlayer));

        SyncDiceFromModel(_engine.State.CurrentTurn.Dice);
        RefreshCommands();
        StatusMessage = "Your turn! Click ROLL DICE to begin.";
    }

    private void OnToggleDie(int dieId)
    {
        if (IsAnimating || IsAiTurn) return;
        _engine.ToggleDieSelection(dieId);
        SyncDiceFromModel(_engine.State.CurrentTurn.Dice);
        RefreshCommands();
    }

    // ── Engine event handlers ─────────────────────────────────────────────

    private void OnTurnStateChanged(object? sender, TurnState turn)
    {
        RunOnUi(() =>
        {
            TurnPoints = turn.AccumulatedTurnPoints;
            SyncDiceFromModel(turn.Dice);

            HumanPlayer?.Sync();
            ComputerPlayer?.Sync();

            bool humanActive = turn.CurrentPlayer == _engine.State.HumanPlayer;
            if (HumanPlayer != null) HumanPlayer.IsActivePlayer = humanActive;
            if (ComputerPlayer != null) ComputerPlayer.IsActivePlayer = !humanActive;

            IsAiTurn = turn.Phase == TurnPhase.AiTurn;

            // If AI turn just started and not already running, kick off AI execution
            if (IsAiTurn && turn.CurrentPlayer?.Type == PlayerType.Computer && !_aiTurnRunning)
            {
                StartAiTurn();
            }

            RefreshCommands();
        });
    }

    private void OnRollScored(object? sender, ScoringResult result)
    {
        RunOnUi(() => SyncDiceFromModel(_engine.State.CurrentTurn.Dice));
    }

    private void OnMessageChanged(object? sender, string msg)
    {
        RunOnUi(() => StatusMessage = msg);
    }

    // Safely run on UI thread whether already there or not
    private static void RunOnUi(Action action)
    {
        var dispatcher = Application.Current.Dispatcher;
        if (dispatcher.CheckAccess())
            action();
        else
            dispatcher.BeginInvoke(action);
    }

    private void OnGameOver(object? sender, GameState state)
    {
        RunOnUi(() =>
        {
            IsAiTurn = false;
            _aiTurnRunning = false;
            HumanPlayer?.Sync();
            ComputerPlayer?.Sync();
            RefreshCommands();

            var winner = state.Winner;
            string winMsg = winner?.Type == PlayerType.Human
                ? $"YOU WIN! Final score: {state.HumanPlayer.TotalScore} vs {state.ComputerPlayer.TotalScore}"
                : $"Computer wins! {state.ComputerPlayer.TotalScore} vs {state.HumanPlayer.TotalScore}";

            StatusMessage = winMsg;

            var dialog = new Views.GameOverDialog(state)
            {
                Owner = Application.Current.MainWindow
            };
            dialog.ShowDialog();

            if (dialog.PlayAgain)
                OnNewGame();
        });
    }

    private async void OnDiceRolling(object? sender, bool isRolling)
    {
        if (!isRolling) return;

        // Already on UI thread (called from AI async loop via BeginInvoke path)
        IsAnimating = true;
        var rollingDice = Dice.Where(d => !d.IsLocked).ToList();
        await DiceAnimationHelper.AnimateRollAsync(rollingDice);
        SyncDiceFromModel(_engine.State.CurrentTurn.Dice);
        IsAnimating = false;
        RefreshCommands();
    }

    // ── AI turn orchestration ─────────────────────────────────────────────

    private async void StartAiTurn()
    {
        _aiTurnRunning = true;
        var ct = _aiCts?.Token ?? CancellationToken.None;
        try
        {
            await _engine.ExecuteAiTurnAsync(ct);
        }
        finally
        {
            _aiTurnRunning = false;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void SyncDiceFromModel(IEnumerable<Die> modelDice)
    {
        var diceList = modelDice.ToList();
        for (int i = 0; i < Dice.Count && i < diceList.Count; i++)
            Dice[i].SyncFromModel(diceList[i]);
    }

    private void RefreshCommands()
    {
        OnPropertyChanged(nameof(CanRollBtn));
        OnPropertyChanged(nameof(CanBankBtn));
        OnPropertyChanged(nameof(CanConfirmBtn));

        (RollCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (BankCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ConfirmSelectionCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}
