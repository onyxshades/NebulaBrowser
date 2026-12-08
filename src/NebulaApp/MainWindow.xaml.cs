using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace NebulaApp;

public partial class MainWindow : Window
{
    private readonly string _homePage = "https://www.google.com";
    private readonly string _profileFolder;
    private readonly string _stateFolder;

    public MainWindow()
    {
        InitializeComponent();
        _profileFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NebulaBrowser", "Profiles");
        _stateFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NebulaBrowser");
        Directory.CreateDirectory(_profileFolder);
        Directory.CreateDirectory(_stateFolder);
        NewTab();
    }

    private async void NewTab(string? url = null)
    {
        var browser = new WebView2
        {
            DefaultBackgroundColor = System.Drawing.Color.FromArgb(9, 11, 16)
        };

        var tab = new TabItem
        {
            Header = "New Tab",
            Tag = browser,
            Style = FindResource("NebulaTabStyle") as Style
        };

        Tabs.Items.Add(tab);
        Tabs.SelectedItem = tab;

        await InitializeBrowserAsync(browser);

        browser.SourceChanged += (_, __) =>
        {
            if (Tabs.SelectedItem == tab)
                AddressBar.Text = browser.Source?.ToString() ?? "";
        };
        browser.CoreWebView2.DocumentTitleChanged += (_, __) =>
            tab.Header = string.IsNullOrWhiteSpace(browser.CoreWebView2.DocumentTitle)
                ? "New Tab" : browser.CoreWebView2.DocumentTitle;
        browser.CoreWebView2.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            NewTab(e.Uri);
        };
        browser.CoreWebView2.DownloadStarting += (_, e) =>
        {
            AddressBar.ToolTip = $"Downloading: {e.DownloadOperation.Uri}";
        };
        browser.NavigationStarting += (_, e) => RecordHistory(e.Uri);

        browser.CoreWebView2.Navigate(url ?? _homePage);
        ShowActiveBrowser();
    }

    private async System.Threading.Tasks.Task InitializeBrowserAsync(WebView2 browser)
    {
        var environment = await CoreWebView2Environment.CreateAsync(null, _profileFolder);
        await browser.EnsureCoreWebView2Async(environment);
        browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
        browser.CoreWebView2.Settings.AreDevToolsEnabled = true;
        browser.CoreWebView2.Settings.IsBuiltInErrorPageEnabled = true;
        browser.CoreWebView2.Settings.IsPinchZoomEnabled = true;
    }

    private WebView2? ActiveBrowser()
    {
        return Tabs.SelectedItem is TabItem tab ? tab.Tag as WebView2 : null;
    }

    private void ShowActiveBrowser()
    {
        BrowserHost.Children.Clear();
        if (ActiveBrowser() is WebView2 browser)
            BrowserHost.Children.Add(browser);
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowActiveBrowser();
        if (ActiveBrowser()?.CoreWebView2 != null)
            AddressBar.Text = ActiveBrowser()?.CoreWebView2.Source;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else
            DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void NewTabButton_Click(object sender, RoutedEventArgs e) => NewTab();

    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        if (Tabs.SelectedItem is not TabItem tab) return;
        var browser = tab.Tag as WebView2;
        browser?.Dispose();
        Tabs.Items.Remove(tab);
        if (Tabs.Items.Count == 0) NewTab();
    }

    private void Home_Click(object sender, RoutedEventArgs e) => ActiveBrowser()?.CoreWebView2.Navigate(_homePage);

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveBrowser()?.CanGoBack == true) ActiveBrowser()?.GoBack();
    }

    private void Forward_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveBrowser()?.CanGoForward == true) ActiveBrowser()?.GoForward();
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => ActiveBrowser()?.Reload();

    private void DevTools_Click(object sender, RoutedEventArgs e) =>
        ActiveBrowser()?.CoreWebView2.OpenDevToolsWindow();

    private async void Bookmark_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveBrowser()?.CoreWebView2 == null) return;
        await StateStore.AddBookmarkAsync(_stateFolder,
            ActiveBrowser()!.CoreWebView2.DocumentTitle,
            ActiveBrowser()!.CoreWebView2.Source);
        AddressBar.ToolTip = "Bookmark saved";
    }

    private void Incognito_Click(object sender, RoutedEventArgs e)
    {
        if (ActiveBrowser()?.CoreWebView2 == null) return;
        var profile = Path.Combine(_profileFolder, "Incognito", Guid.NewGuid().ToString("N"));
        _ = OpenInTemporaryProfileAsync(ActiveBrowser()!, profile);
    }

    private async System.Threading.Tasks.Task OpenInTemporaryProfileAsync(WebView2 browser, string profile)
    {
        var environment = await CoreWebView2Environment.CreateAsync(null, profile);
        await browser.EnsureCoreWebView2Async(environment);
        AddressBar.ToolTip = "Temporary profile active";
    }

    private void AddressBar_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (ActiveBrowser()?.CoreWebView2 == null) return;

        var target = AddressBar.Text.Trim();
        if (target.Length == 0) return;
        target = NativeUrl.Normalize(target);
        AddressBar.Text = target;
        ActiveBrowser()!.CoreWebView2.Navigate(target);
    }

    private void RecordHistory(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) return;
        _ = StateStore.AddHistoryAsync(_stateFolder, uri.AbsoluteUri);
    }
}

internal static class NativeUrl
{
    [DllImport("Nebula.Native.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern IntPtr nebula_normalize_url([MarshalAs(UnmanagedType.LPStr)] string input);

    public static string Normalize(string input)
    {
        try
        {
            var pointer = nebula_normalize_url(input);
            return Marshal.PtrToStringAnsi(pointer) ?? input;
        }
        catch (DllNotFoundException)
        {
            if (input.Contains(".") && !input.Contains(' '))
                return input.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || input.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    ? input : "https://" + input;
            return "https://www.google.com/search?q=" + Uri.EscapeDataString(input);
        }
    }
}

internal sealed record Bookmark(string Title, string Url, DateTimeOffset SavedAt);
internal sealed record HistoryEntry(string Url, DateTimeOffset VisitedAt);

internal static class StateStore
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public static async System.Threading.Tasks.Task AddBookmarkAsync(string folder, string title, string url)
    {
        await Gate.WaitAsync();
        try
        {
            var path = Path.Combine(folder, "bookmarks.json");
            var entries = await ReadAsync<Bookmark>(path);
            entries.RemoveAll(x => x.Url == url);
            entries.Insert(0, new Bookmark(title, url, DateTimeOffset.UtcNow));
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(entries));
        }
        finally { Gate.Release(); }
    }

    public static async System.Threading.Tasks.Task AddHistoryAsync(string folder, string url)
    {
        await Gate.WaitAsync();
        try
        {
            var path = Path.Combine(folder, "history.json");
            var entries = await ReadAsync<HistoryEntry>(path);
            entries.Insert(0, new HistoryEntry(url, DateTimeOffset.UtcNow));
            if (entries.Count > 1000) entries.RemoveRange(1000, entries.Count - 1000);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(entries));
        }
        finally { Gate.Release(); }
    }

    private static async System.Threading.Tasks.Task<List<T>> ReadAsync<T>(string path)
    {
        if (!File.Exists(path)) return new List<T>();
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream) ?? new List<T>();
    }
}
