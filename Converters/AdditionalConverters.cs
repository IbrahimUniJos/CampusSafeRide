using System.Globalization;

namespace CampusSafeRide.Converters;

public class BoolToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool boolValue)
        {
            if (parameter is string paramString)
            {
                var parts = paramString.Split('|');
                if (parts.Length == 2)
                {
                    var trueColorString = parts[0];
                    var falseColorString = parts[1];
                    
                    try
                    {
                        var targetColor = boolValue ? trueColorString : falseColorString;
                        
                        // Handle special color names
                        return targetColor switch
                        {
                            "White" => Colors.White,
                            "Transparent" => Colors.Transparent,
                            "#6C757D" => Color.FromArgb("#6C757D"),
                            "#667EEA" => Color.FromArgb("#667EEA"),
                            _ when targetColor.StartsWith("#") => Color.FromArgb(targetColor),
                            _ => Color.FromArgb(targetColor)
                        };
                    }
                    catch
                    {
                        // Fallback to default colors if parsing fails
                        return boolValue ? Colors.Green : Colors.Red;
                    }
                }
            }
            
            return boolValue ? Colors.Green : Colors.Red;
        }
        return Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class InvertedStringToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return string.IsNullOrEmpty(value?.ToString());
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool boolValue && parameter is string paramString)
        {
            var parts = paramString.Split('|');
            if (parts.Length == 2)
            {
                return boolValue ? parts[0] : parts[1];
            }
        }
        return value?.ToString() ?? string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}