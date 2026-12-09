using System.Globalization;

namespace WinClean.Core;

public static class SizeFormatter
{
    private static readonly string[] Units = { "bytes", "KB", "MB", "GB", "TB", "PB" };

    /// <summary>
    /// Formats a byte count the way Windows Explorer does (1 KB = 1024 bytes),
    /// e.g. "512 bytes", "1.5 KB", "23.4 GB".
    /// </summary>
    public static string Format(long bytes, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        if (bytes < 1024)
            return string.Create(culture, $"{bytes} {(bytes == 1 ? "byte" : "bytes")}");

        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        string format = value >= 100 ? "0" : value >= 10 ? "0.#" : "0.##";
        return value.ToString(format, culture) + " " + Units[unit];
    }
}
