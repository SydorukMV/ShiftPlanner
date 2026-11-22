using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace ShiftPlanner.Desktop.Converters;

public sealed class ShiftStatusConverter : IValueConverter
{
    public static readonly ShiftStatusConverter Instance = new();

    private static readonly IBrush Published = new SolidColorBrush(Color.Parse("#2E7D32"));
    private static readonly IBrush Draft = new SolidColorBrush(Color.Parse("#5F6B7A"));
    private static readonly IBrush Cancelled = new SolidColorBrush(Color.Parse("#C62828"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var status = value as string;
        if (typeof(IBrush).IsAssignableFrom(targetType))
        {
            return status switch
            {
                "Published" => Published,
                "Cancelled" => Cancelled,
                _ => Draft
            };
        }

        return status switch
        {
            "Published" => "Опубліковано",
            "Cancelled" => "Скасовано",
            "Draft" => "Чернетка",
            _ => status
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
