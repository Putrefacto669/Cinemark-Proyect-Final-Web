using Microsoft.AspNetCore.WebUtilities;

namespace CineNova.Services;

/// <summary>Utilidades para los enlaces de tráiler de YouTube.</summary>
public static class YouTube
{
    /// <summary>
    /// Extrae el identificador de 11 caracteres de un enlace HTTPS de YouTube
    /// (watch?v=, youtu.be, /embed/ o /shorts/). Devuelve null si no es válido.
    /// </summary>
    public static string? GetVideoId(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https")
            return null;

        var host = uri.Host.ToLowerInvariant();
        string? id = null;

        if (host == "youtu.be")
        {
            id = uri.AbsolutePath.Trim('/').Split('/')[0];
        }
        else if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com")
        {
            if (uri.AbsolutePath == "/watch")
            {
                id = QueryHelpers.ParseQuery(uri.Query).TryGetValue("v", out var v) ? v.ToString() : null;
            }
            else if (uri.AbsolutePath.StartsWith("/embed/") || uri.AbsolutePath.StartsWith("/shorts/"))
            {
                id = uri.AbsolutePath.Split('/').ElementAtOrDefault(2);
            }
        }

        bool valid = id?.Length == 11 && id.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-');
        return valid ? id : null;
    }
}
