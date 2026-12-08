using System.IO;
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
    private string _searchEngine = "https://www.google.com/search?q=";

    public MainWindow()
    {
        InitializeComponent();
        _profileFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NebulaBrowser", "Profiles");
        _stateFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NebulaBrowser");
        Directory.CreateDirectory(_profileFolder);
        Directory.CreateDirectory(_stateFolder);
        LoadSettings();
        NewTab();
    }

    private async void NewTab(string? url = null)
    {
        var browser = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.FromArgb(9, 11, 16) };
        var tab = new TabItem { Header = "New Tab", Tag = browser, Style = FindResource("NebulaTabStyle") as Style };
        Tabs.Items.Add(tab);
        Tabs.SelectedItem = tab;

        await InitializeBrowserAsync(browser);

        browser.CoreWebView2.SourceChanged += (_, __) =>
        {
            if (Tabs.SelectedItem == tab)
            {
                AddressBar.Text = browser.Source?.ToString() ?? "";
                SettingsPanel.Visibility = Visibility.Collapsed;
                BrowserHost.Visibility = Visibility.Visible;
            }
        };
        browser.CoreWebView2.DocumentTitleChanged += (_, __) =>
            tab.Header = string.IsNullOrWhiteSpace(browser.CoreWebView2.DocumentTitle) ? "New Tab" : browser.CoreWebView2.DocumentTitle;
        browser.CoreWebView2.NewWindowRequested += (_, e) => { e.Handled = true; NewTab(e.Uri); };
        browser.CoreWebView2.NavigationStarting += (_, e) => RecordHistory(e.Uri);

        browser.CoreWebView2.Navigate(url ?? _homePage);
        ShowActiveBrowser();
    }

    private async System.Threading.Tasks.Task InitializeBrowserAsync(WebView2 browser)
    {
        var environment = await CoreWebView2Environment.CreateAsync(null, _profileFolder);
        await browser.EnsureCoreWebView2Async(environment);
        browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
        browser.CoreWebView2.Settings.AreDevToolsEnabled = DeveloperToolsToggle?.IsChecked == true;
        browser.CoreWebView2.Settings.IsScriptEnabled = JavaScriptToggle?.IsChecked == true;
        browser.CoreWebView2.Settings.IsBuiltInErrorPageEnabled = true;
    }

    private WebView2? ActiveBrowser() => Tabs.SelectedItem is TabItem tab ? tab.Tag as WebView2 : null;

    private void ShowActiveBrowser()
    {
        BrowserHost.Children.Clear();
        if (ActiveBrowser() is WebView2 browser) BrowserHost.Children.Add(browser);
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowActiveBrowser();
        if (ActiveBrowser()?.CoreWebView2 != null)
            AddressBar.Text = ActiveBrowser()!.CoreWebView2.Source;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void NewTabButton_Click(object sender, RoutedEventArgs e) => NewTab();
    private void Home_Click(object sender, RoutedEventArgs e) => ActiveBrowser()?.CoreWebView2.Navigate(_homePage);
    private void Back_Click(object sender, RoutedEventArgs e) { if (ActiveBrowser()?.CanGoBack == true) ActiveBrowser()?.GoBack(); }
    private void Forward_Click(object sender, RoutedEventArgs e) { if (ActiveBrowser()?.CanGoForward == true) ActiveBrowser()?.GoForward(); }
    private void Reload_Click(object sender, RoutedEventArgs e) => ActiveBrowser()?.Reload();
    private void DevTools_Click(object sender, RoutedEventArgs e) => ActiveBrowser()?.CoreWebView2.OpenDevToolsWindow();

    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        if (Tabs.SelectedItem is not TabItem tab) return;
        (tab.Tag as WebView2)?.Dispose();
        Tabs.Items.Remove(tab);
        if (Tabs.Items.Count == 0) NewTab();
    }

    private async void Bookmark_Click(object sender, RoutedEventArgs e)
    {
        var browser = ActiveBrowser();
        if (browser?.CoreWebView2 == null) return;
        await StateStore.AddBookmarkAsync(_stateFolder, browser.CoreWebView2.DocumentTitle, browser.CoreWebView2.Source);
        AddressBar.ToolTip = "Bookmark saved";
    }

    private void History_Click(object sender, RoutedEventArgs e)
    {
        BrowserHost.Visibility = Visibility.Collapsed;
        SettingsPanel.Visibility = Visibility.Visible;
        AddressBar.Text = "nebula://history";
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        BrowserHost.Visibility = Visibility.Collapsed;
        SettingsPanel.Visibility = Visibility.Visible;
        AddressBar.Text = "nebula://settings";
    }

    private void AddressBar_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        var text = AddressBar.Text.Trim();
        if (text.Length == 0) return;

        if (text.Equals("nebula://settings", StringComparison.OrdinalIgnoreCase))
        {
            Settings_Click(sender, new RoutedEventArgs());
            return;
        }
        if (text.Equals("nebula://history", StringComparison.OrdinalIgnoreCase))
        {
            History_Click(sender, new RoutedEventArgs());
            return;
        }

        var target = NativeUrl.Normalize(text, _searchEngine);
        AddressBar.Text = target;
        if (ActiveBrowser()?.CoreWebView2 != null)
        {
            BrowserHost.Visibility = Visibility.Visible;
            SettingsPanel.Visibility = Visibility.Collapsed;
            ActiveBrowser()!.CoreWebView2.Navigate(target);
        }
    }

    private void SearchEngineChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SearchEngineBox.SelectedItem is ComboBoxItem item && item.Tag is string url)
        {
            _searchEngine = url;
            SaveSettings();
        }
    }

    private void JavaScriptChanged(object sender, RoutedEventEventArgs e) => ApplyAndSaveSettings();
    private void DeveloperToolsChanged(object sender, RoutedEventEventArgs e) => ApplyAndSaveSettings();

    private void ApplyAndSaveSettings()
    {
        foreach (TabItem tab in Tabs.Items)
        {
            if (tab.Tag is WebView2 browser && browser.CoreWebView2 != null)
            {
                browser.CoreWebView2.Settings.IsScriptEnabled = JavaScriptToggle?.IsChecked == true;
                browser.CoreWebView2.Settings.AreDevToolsEnabled = DeveloperToolsToggle?.IsChecked == true;
            }
        }
        SaveSettings();
    }

    private async void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        var path = Path.Combine(_stateFolder, "history.json");
        if (File.Exists(path)) await File.WriteAllTextAsync(path, "[]");
        AddressBar.ToolTip = "History cleared";
    }

    private void LoadSettings()
    {
        var path = Path.Combine(_stateFolder, "settings.json");
        if (!File.Exists(path)) return;
        try
        {
            var json = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            _searchEngine = json.TryGetProperty("searchEngine", out var search) ? search.GetString() ?? _searchEngine : _searchEngine;
            if (JavaScriptToggle != null) JavaScriptToggle.IsChecked = !json.TryGetProperty("javascript", out var js) || js.GetBoolean();
            if (DeveloperToolsToggle != null) DeveloperToolsToggle.IsChecked = !json.TryGetProperty("developerTools", out var dev) || dev.GetBoolean();
        }
        catch { }
    }

    private void SaveSettings()
    {
        var settings = new
        {
            searchEngine = _searchEngine,
            javascript = JavaScriptToggle?.IsChecked == true,
            developerTools = DeveloperToolsToggle?.IsChecked == true
        };
        File.WriteAllText(Path.Combine(_stateFolder, "settings.json"), JsonSerializer.Serialize(settings));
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
    [System.Runtime.InteropServices.DllImport("Nebula.Native.dll", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl, CharSet = System.Runtime.InteropServices.CharSet.Ansi)]
    private static extern IntPtr nebula_normalize_url([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPStr)] string input);

    public static string Normalize(string input, string searchEngine)
    {
        try
        {
            var pointer = nebula_normalize_url(input);
            var native = System.Runtime.InteropServices.Marshal.PtrToStringAnsi(pointer);
            if (!string.IsNullOrWhiteSpace(native) && (native.StartsWith("http", StringComparison.OrdinalIgnoreCase) || native.StartsWith("about:", StringComparison.OrdinalIgnoreCase)))
                return native;
        }
        catch (DllNotFoundException) { }

        if (input.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || input.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return input;
        if (input.Contains('.') && !input.Contains(' ')) return "https://" + input;
        return searchEngine + Uri.EscapeDataString(input);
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
            var entries = await ReadJsonAsync<Bookmark>(path);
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
            var entries = await ReadJsonAsync<HistoryEntry>(path);
            entries.Insert(0, new HistoryEntry(url, DateTimeOffset.UtcNow));
            if (entries.Count > 1000) entries.RemoveRange(1000, entries.Count - 1000);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(entries));
        }
        finally { Gate.Release(); }
    }
    private static async System.Threading.Tasks.Task<List<T>> ReadJsonAsync<T>(string path)
    {
        if (!File.Exists(path)) return new List<T>();
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream) ?? new List<T>();
    }
}
