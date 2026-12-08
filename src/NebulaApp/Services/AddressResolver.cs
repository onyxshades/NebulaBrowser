namespace NebulaApp.Services;

public static class AddressResolver
{
    public static string Resolve(string input, string searchEngine)
    {
        var text = input.Trim();
        if (text.Length == 0) return "about:blank";

        if (Uri.TryCreate(text, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
            return absolute.AbsoluteUri;

        if (text.Contains(' ') || !text.Contains('.'))
            return SearchUrl(searchEngine, text);

        var candidate = "https://" + text;
        return Uri.TryCreate(candidate, UriKind.Absolute, out var website) ? website.AbsoluteUri : SearchUrl(searchEngine, text);
    }

    private static string SearchUrl(string engine, string query)
    {
        var baseUrl = engine switch
        {
            "Bing" => "https://www.bing.com/search?q=",
            "DuckDuckGo" => "https://duckduckgo.com/?q=",
            _ => "https://www.google.com/search?q="
        };
        return baseUrl + Uri.EscapeDataString(query);
    }
}
