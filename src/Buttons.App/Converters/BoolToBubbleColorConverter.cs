using System.Globalization;

namespace Buttons.App.Converters;

public sealed class BoolToBubbleColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true
            ? Application.Current!.Resources["BubbleMine"]
            : Application.Current!.Resources["BubbleTheirs"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
