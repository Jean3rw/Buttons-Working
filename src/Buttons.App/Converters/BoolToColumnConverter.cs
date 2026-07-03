using System.Globalization;

namespace Buttons.App.Converters;

/// <summary>Puts my own messages in the right column, the peer's in the left.</summary>
public sealed class BoolToColumnConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? 1 : 0;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
