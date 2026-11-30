using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using portfolio.Models;

namespace portfolio.Services;

// Small helpers used by the Razor views (icons, cover pictures, short texts).
public static class Ui
{
    // <svg><use href="#i-name"/></svg>  (the symbols live in Views/Shared/_Icons.cshtml)
    // `name` and `cssClass` are always literals written in the views, never user input.
    public static IHtmlContent Icon(this IHtmlHelper html, string name, string? cssClass = null)
    {
        var cls = string.IsNullOrEmpty(cssClass) ? "ic" : "ic " + cssClass;
        return new HtmlString(
            $"<svg class=\"{cls}\" aria-hidden=\"true\" focusable=\"false\"><use href=\"#i-{name}\"></use></svg>");
    }

    // The picture shown for a project: its first photo, otherwise one of the
    // painted covers. Pass the result through Url.Content(...).
    public static string CoverOf(Project p) =>
        SafeImage(p.Images.FirstOrDefault()?.PublicUrl) ?? Fallback(p.ProjectId);

    public static string Fallback(long id) => 
        $"~/img/covers/cover-{(int)(Math.Abs(id) % 4) + 1}.webp";

    // Only uploaded files and http(s) pictures are ever used as an <img> source.
    public static string? SafeImage(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (url.StartsWith("/uploads/", StringComparison.Ordinal)) return url;
        return LinkHelper.IsSafe(url) ? url : null;
    }

    public static string Plural(int n, string one, string many) =>
        n == 1 ? $"{n} {one}" : $"{n} {many}";

    // Short preview of a longer text, cut at a word boundary.
    public static string Excerpt(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var t = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (t.Length <= max) return t;
        var cut = t.LastIndexOf(' ', max);
        return (cut > max / 2 ? t[..cut] : t[..max]).TrimEnd(',', '.', ';', ':', ' ') + "…";
    }

    // "Semester · Academic year", whichever parts exist
    public static string Term(Course c) =>
        string.Join(" · ", new[] { c.Semester, c.AcademicYear }.Where(s => !string.IsNullOrWhiteSpace(s)));
}
