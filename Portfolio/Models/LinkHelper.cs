namespace portfolio.Models;

public static class LinkHelper
{
    // Accepts "youtube.com/..." or "https://youtube.com/...".
    // Only http/https links are allowed (blocks javascript:, data:, etc.).
    public static bool TryNormalize(string? raw, out string url)
    {
        url = string.Empty;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var s = raw.Trim();
        if (!s.Contains("://")) s = "https://" + s;

        if (!Uri.TryCreate(s, UriKind.Absolute, out var u)) return false;
        if (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps) return false;
        if (!u.Host.Contains('.')) return false;

        var abs = u.AbsoluteUri;
        if (abs.Length > 500) return false;

        url = abs;
        return true;
    }
     
    // Used by views as a last safety check before rendering an href.
    public static bool IsSafe(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) &&
        (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps);

    public static string Platform(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return "Link";

        var h = u.Host.ToLowerInvariant();
        if (h.StartsWith("www.")) h = h.Substring(4);

        bool Is(string d) => h == d || h.EndsWith("." + d);

        if (Is("youtube.com") || h == "youtu.be") return "YouTube";
        if (Is("facebook.com") || Is("fb.com") || h == "fb.watch" || h == "fb.me") return "Facebook";
        if (Is("instagram.com")) return "Instagram";
        if (Is("drive.google.com") || Is("docs.google.com")) return "Google Drive";
        if (Is("github.com")) return "GitHub";
        return h;
    }

    public static string Css(string platform) => platform switch
    {
        "YouTube" => "link-youtube",
        "Facebook" => "link-facebook",
        "Instagram" => "link-instagram",
        "Google Drive" => "link-drive",
        "GitHub" => "link-github",
        _ => "link-other"
    };
}
