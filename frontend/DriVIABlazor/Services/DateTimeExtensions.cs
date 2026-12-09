using System.Globalization;

namespace DriVIABlazor.Services;

public static class DateTimeExtensions
{
    public static string ToStandardDateTime(this DateTime value)
    {
        return value.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
    }
}