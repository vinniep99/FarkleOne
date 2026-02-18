using FarkleOne.Models;

namespace FarkleOne.ViewModels;

public class PlayerViewModel : BaseViewModel
{
    private Player _player;
    private bool _isActivePlayer;

    public PlayerViewModel(Player player)
    {
        _player = player;
    }

    public string Name => _player.Name;
    public PlayerType Type => _player.Type;

    public int TotalScore => _player.TotalScore;
    public bool IsOnBoard => _player.IsOnBoard;

    public bool IsActivePlayer
    {
        get => _isActivePlayer;
        set => SetField(ref _isActivePlayer, value);
    }

    public void Sync()
    {
        OnPropertyChanged(nameof(TotalScore));
        OnPropertyChanged(nameof(IsOnBoard));
    }
}
