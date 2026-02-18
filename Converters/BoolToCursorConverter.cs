using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;

namespace FarkleOne.Converters;

[ValueConversion(typeof(bool), typeof(Cursor))]
public class BoolToCursorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool b && b ? Cursors.Hand : Cursors.Arrow;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
