using Microsoft.AspNetCore.WebUtilities;

namespace BlazorApp.Services;

/// <summary>
/// Lessons store a plain video URL (YouTube link, Vimeo link, or a direct file/uploaded-material
/// URL). YouTube/Vimeo "watch" pages refuse to render inside an &lt;iframe&gt; or &lt;video&gt;
/// tag - they need their dedicated embed URL format instead.
/// </summary>
public static class VideoUrlHelper
{
    public static string? ToEmbedUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return null;

        var host = uri.Host.ToLowerInvariant();

        if (host.Contains("youtu.be"))
        {
            var id = uri.AbsolutePath.Trim('/');
            return string.IsNullOrEmpty(id) ? null : $"https://www.youtube.com/embed/{id}";
        }

        if (host.Contains("youtube.com"))
        {
            if (uri.AbsolutePath.StartsWith("/embed/", StringComparison.OrdinalIgnoreCase))
                return url;

            var query = QueryHelpers.ParseQuery(uri.Query);
            return query.TryGetValue("v", out var v) && !string.IsNullOrEmpty(v)
                ? $"https://www.youtube.com/embed/{v}"
                : null;
        }

        if (host.Contains("vimeo.com"))
        {
            var id = uri.AbsolutePath.Trim('/');
            return string.IsNullOrEmpty(id) ? null : $"https://player.vimeo.com/video/{id}";
        }

        return null;
    }
}
