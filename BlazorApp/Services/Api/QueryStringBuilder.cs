using System.Web;

namespace BlazorApp.Services.Api;

public static class QueryStringBuilder
{
    public static string Build(object? filter)
    {
        if (filter == null) return string.Empty;

        var parts = new List<string>();

        foreach (var prop in filter.GetType().GetProperties())
        {
            var value = prop.GetValue(filter);
            if (value is null) continue;

            var stringValue = value switch
            {
                DateTime dt => dt.ToString("O"),
                bool b => b.ToString(),
                _ => value.ToString()
            };

            if (string.IsNullOrWhiteSpace(stringValue)) continue;

            parts.Add($"{prop.Name}={HttpUtility.UrlEncode(stringValue)}");
        }

        return parts.Count > 0 ? "?" + string.Join("&", parts) : string.Empty;
    }
}
