namespace NebulaApp.Models;

public sealed class BookmarkEntry
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTimeOffset SavedAt { get; set; }
    public string DisplayTitle => $"{(string.IsNullOrWhiteSpace(Title) ? Url : Title)}    ·    {Url}";
}
