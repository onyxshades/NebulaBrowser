namespace NebulaApp.Services;

public enum InternalPage
{
    Settings,
    History,
    Bookmarks,
    Shortcuts
}

public static class InternalPageRouter
{
    public static bool TryParse(string address, out InternalPage page)
    {
        page = address.Trim().ToLowerInvariant() switch
        {
            "nebula://settings" => InternalPage.Settings,
            "nebula://history" => InternalPage.History,
            "nebula://bookmarks" => InternalPage.Bookmarks,
            "nebula://shortcuts" => InternalPage.Shortcuts,
            _ => (InternalPage)(-1)
        };
        return Enum.IsDefined(page);
    }

    public static string ToAddress(InternalPage page) => page switch
    {
        InternalPage.Settings => "nebula://settings",
        InternalPage.History => "nebula://history",
        InternalPage.Bookmarks => "nebula://bookmarks",
        InternalPage.Shortcuts => "nebula://shortcuts",
        _ => "nebula://settings"
    };
}
