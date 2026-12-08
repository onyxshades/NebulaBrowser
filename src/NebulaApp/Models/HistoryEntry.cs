namespace NebulaApp.Models;

public sealed class HistoryEntry
{
    public string Url { get; set; } = "";
    public DateTimeOffset VisitedAt { get; set; }
    public string DisplayTitle => $"{(Uri.TryCreate(Url, UriKind.Absolute, out var uri) ? uri.Host : Url)}    ·    {VisitedAt.ToLocalTime():g}    ·    {Url}";
}
