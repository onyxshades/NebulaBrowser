namespace NebulaApp.Models;

public sealed class BrowserPreferences
{
    public string HomePage { get; set; } = "https://www.google.com";
    public string SearchEngine { get; set; } = "Google";
    public bool JavaScriptEnabled { get; set; } = true;
    public bool DeveloperToolsEnabled { get; set; } = true;
    public string Theme { get; set; } = "dark";
}
