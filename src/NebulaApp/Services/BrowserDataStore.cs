using System.IO;
using System.Text.Json;
using NebulaApp.Models;

namespace NebulaApp.Services;

public sealed class BrowserDataStore
{
    private readonly string _historyPath;
    private readonly string _bookmarksPath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public BrowserDataStore(string folder)
    {
        Directory.CreateDirectory(folder);
        _historyPath = Path.Combine(folder, "history.json");
        _bookmarksPath = Path.Combine(folder, "bookmarks.json");
    }

    public async Task<List<HistoryEntry>> GetHistoryAsync()
    {
        await _gate.WaitAsync();
        try { return await ReadAsync<HistoryEntry>(_historyPath); }
        finally { _gate.Release(); }
    }

    public async Task<List<BookmarkEntry>> GetBookmarksAsync()
    {
        await _gate.WaitAsync();
        try { return await ReadAsync<BookmarkEntry>(_bookmarksPath); }
        finally { _gate.Release(); }
    }

    public async Task AddHistoryAsync(string url)
    {
        await _gate.WaitAsync();
        try
        {
            var entries = await ReadAsync<HistoryEntry>(_historyPath);
            entries.Insert(0, new HistoryEntry { Url = url, VisitedAt = DateTimeOffset.UtcNow });
            if (entries.Count > 1000) entries.RemoveRange(1000, entries.Count - 1000);
            await WriteAsync(_historyPath, entries);
        }
        finally { _gate.Release(); }
    }

    public async Task AddBookmarkAsync(string title, string url)
    {
        await _gate.WaitAsync();
        try
        {
            var entries = await ReadAsync<BookmarkEntry>(_bookmarksPath);
            entries.RemoveAll(entry => string.Equals(entry.Url, url, StringComparison.OrdinalIgnoreCase));
            entries.Insert(0, new BookmarkEntry { Title = title, Url = url, SavedAt = DateTimeOffset.UtcNow });
            await WriteAsync(_bookmarksPath, entries);
        }
        finally { _gate.Release(); }
    }

    public async Task ClearHistoryAsync()
    {
        await _gate.WaitAsync();
        try { await WriteAsync(_historyPath, new List<HistoryEntry>()); }
        finally { _gate.Release(); }
    }

    public async Task ClearBookmarksAsync()
    {
        await _gate.WaitAsync();
        try { await WriteAsync(_bookmarksPath, new List<BookmarkEntry>()); }
        finally { _gate.Release(); }
    }

    private static async Task<List<T>> ReadAsync<T>(string path)
    {
        if (!File.Exists(path)) return new List<T>();
        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<List<T>>(stream) ?? new List<T>();
        }
        catch (JsonException) { return new List<T>(); }
    }

    private static async Task WriteAsync<T>(string path, List<T> entries)
    {
        var temporaryPath = path + ".tmp";
        await using (var stream = File.Create(temporaryPath))
            await JsonSerializer.SerializeAsync(stream, entries, JsonOptions);
        File.Move(temporaryPath, path, true);
    }
}
