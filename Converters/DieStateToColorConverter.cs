using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using FarkleOne.Models;

namespace FarkleOne.Converters;

[ValueConversion(typeof(DieState), typeof(Brush))]
public class DieStateToBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush InPlayBrush = new(Color.FromRgb(26, 92, 42));
    private static readonly SolidColorBrush KeptBrush = new(Color.FromRgb(212, 175, 55));
    private static readonly SolidColorBrush ScoredBrush = new(Color.FromRgb(30, 60, 35));
    private static readonly SolidColorBrush FarkledBrush = new(Color.FromRgb(80, 20, 20));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is DieState state ? state switch
        {
            DieState.InPlay => InPlayBrush,
            DieState.Kept => KeptBrush,
            DieState.Scored => ScoredBrush,
            DieState.Farkled => FarkledBrush,
            _ => InPlayBrush
        } : InPlayBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

[ValueConversion(typeof(DieState), typeof(Brush))]
public class DieStateToBorderConverter : IValueConverter
{
    private static readonly SolidColorBrush InPlayBrush = new(Color.FromRgb(212, 175, 55));
    private static readonly SolidColorBrush KeptBrush = new(Color.FromRgb(255, 255, 255));
    private static readonly SolidColorBrush ScoredBrush = new(Color.FromRgb(100, 130, 100));
    private static readonly SolidColorBrush FarkledBrush = new(Color.FromRgb(139, 0, 0));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is DieState state ? state switch
        {
            DieState.InPlay => InPlayBrush,
            DieState.Kept => KeptBrush,
            DieState.Scored => ScoredBrush,
            DieState.Farkled => FarkledBrush,
            _ => InPlayBrush
        } : InPlayBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

[ValueConversion(typeof(DieState), typeof(Brush))]
public class DieStateToForegroundConverter : IValueConverter
{
    private static readonly SolidColorBrush LightBrush = new(Color.FromRgb(255, 240, 180));
    private static readonly SolidColorBrush DarkBrush = new(Color.FromRgb(13, 40, 20));
    private static readonly SolidColorBrush GrayBrush = new(Color.FromRgb(160, 180, 160));
    private static readonly SolidColorBrush RedLightBrush = new(Color.FromRgb(255, 180, 180));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is DieState state ? state switch
        {
            DieState.InPlay => LightBrush,
            DieState.Kept => DarkBrush,
            DieState.Scored => GrayBrush,
            DieState.Farkled => RedLightBrush,
            _ => LightBrush
        } : LightBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
