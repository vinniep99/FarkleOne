using FarkleOne.Models;

namespace FarkleOne.ViewModels;

public class DieViewModel : BaseViewModel
{
    private Die _die;
    private bool _isRolling;
    private int _animationFace = 1;

    public DieViewModel(Die die)
    {
        _die = die;
    }

    public int Id => _die.Id;

    public int Face
    {
        get => _die.Face;
        set
        {
            _die.Face = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DieFaceGlyph));
        }
    }

    public DieState State
    {
        get => _die.State;
        set
        {
            _die.State = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSelected));
            OnPropertyChanged(nameof(IsLocked));
            OnPropertyChanged(nameof(IsClickable));
            OnPropertyChanged(nameof(IsFarkled));
        }
    }

    public bool IsSelected => _die.State == DieState.Kept;
    public bool IsLocked => _die.State == DieState.Scored;
    public bool IsClickable => _die.State == DieState.InPlay || _die.State == DieState.Kept;
    public bool IsFarkled => _die.State == DieState.Farkled;

    public bool IsRolling
    {
        get => _isRolling;
        set
        {
            SetField(ref _isRolling, value);
            OnPropertyChanged(nameof(DieFaceGlyph));
        }
    }

    public int AnimationFace
    {
        get => _animationFace;
        set
        {
            SetField(ref _animationFace, value);
            if (_isRolling)
                OnPropertyChanged(nameof(DieFaceGlyph));
        }
    }

    public string DieFaceGlyph => (_isRolling ? _animationFace : _die.Face) switch
    {
        1 => "⚀",
        2 => "⚁",
        3 => "⚂",
        4 => "⚃",
        5 => "⚄",
        6 => "⚅",
        _ => "?"
    };

    public void SyncFromModel(Die die)
    {
        _die = die;
        OnPropertyChanged(nameof(Face));
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(IsSelected));
        OnPropertyChanged(nameof(IsLocked));
        OnPropertyChanged(nameof(IsClickable));
        OnPropertyChanged(nameof(IsFarkled));
        OnPropertyChanged(nameof(DieFaceGlyph));
    }
}
