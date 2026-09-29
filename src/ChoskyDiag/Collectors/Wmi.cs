using System.Management;
using System.Globalization;
using ChoskyDiag.Logging;

namespace ChoskyDiag.Collectors;

internal static class Wmi
{
    internal static IReadOnlyList<WmiRow> Query(string query, SimpleLogger logger)
    {
        var results = new List<WmiRow>();

        if (!OperatingSystem.IsWindows())
        {
            return results;
        }

        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            using var collection = searcher.Get();
            foreach (ManagementObject item in collection)
            {
                using (item)
                {
                    var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    foreach (PropertyData property in item.Properties)
                    {
                        values[property.Name] = CopyValue(property.Value);
                    }

                    results.Add(new WmiRow(values));
                }
            }
        }
        catch (Exception ex)
        {
            logger.Warn($"WMI query failed: {query}", ex);
        }

        return results;
    }

    internal static string StringValue(this WmiRow item, string propertyName, string fallback = "No disponible")
    {
        try
        {
            return item[propertyName]?.ToString()?.Trim() is { Length: > 0 } value ? value : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    internal static long LongValue(this WmiRow item, string propertyName, long fallback = 0)
    {
        try
        {
            return long.TryParse(item[propertyName]?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    internal static int? NullableIntValue(this WmiRow item, string propertyName)
    {
        try
        {
            return int.TryParse(item[propertyName]?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
        }
        catch
        {
            return null;
        }
    }

    private static object? CopyValue(object? value)
    {
        return value switch
        {
            null => null,
            string[] items => items.ToArray(),
            Array array => array.Cast<object?>().Select(item => item?.ToString() ?? string.Empty).ToArray(),
            _ => value
        };
    }
}

internal sealed class WmiRow
{
    private readonly IReadOnlyDictionary<string, object?> _values;

    public WmiRow(IReadOnlyDictionary<string, object?> values)
    {
        _values = values;
    }

    public object? this[string propertyName] => _values.TryGetValue(propertyName, out var value) ? value : null;
}
