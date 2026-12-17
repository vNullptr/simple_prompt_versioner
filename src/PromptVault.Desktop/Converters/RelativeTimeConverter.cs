using System.Globalization;
using System.Windows.Data;

namespace PromptVault.Desktop.Converters;

public class RelativeTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not DateTime date)
        {
            return "";
        }

        var elapsed = DateTime.UtcNow - DateTime.SpecifyKind(date, DateTimeKind.Utc);
        if (elapsed.TotalMinutes < 1)
        {
            return "updated just now";
        }
        if (elapsed.TotalHours < 1)
        {
            return $"updated {(int)elapsed.TotalMinutes} min ago";
        }
        if (elapsed.TotalDays < 1)
        {
            return $"updated {(int)elapsed.TotalHours} h ago";
        }
        return $"updated {(int)elapsed.TotalDays} d ago";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
