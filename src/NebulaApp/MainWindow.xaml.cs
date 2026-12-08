using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using NebulaApp.Models;
using NebulaApp.Services;

namespace NebulaApp;

public partial class MainWindow : Window
{
    private readonly string _profileFolder;
    private readonly string _stateFolder;
    private readonly BrowserDataStore _dataStore;
    private readonly PreferencesStore _preferencesStore;
    private BrowserPreferences _preferences;
    private bool _loadingPreferences;

    public MainWindow()
    {
        InitializeComponent();
        _stateFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NebulaBrowser");
        _profileFolder = Path.Combine(_stateFolder, "Profiles");
        Directory.CreateDirectory(_stateFolder);
        Directory.CreateDirectory(_profileFolder);
        _dataStore = new BrowserDataStore(_stateFolder);
        _preferencesStore = new PreferencesStore(_stateFolder);
        _preferences = _preferencesStore.Load();
        ApplyPreferencesToControls();
        ApplyTheme();
        NewTab();
    }

    private async void NewTab(string? url = null)
    {
        var browser = new WebView2 { DefaultBackgroundColor = System.Drawing.Color.FromArgb(9, 11, 16) };
        var tab = new TabItem { Header = "New Tab", Tag = browser, Style = FindResource("NebulaTabStyle") as Style };
        Tabs.Items.Add(tab);
        Tabs.SelectedItem = tab;
        ShowBrowserPage();

        try
        {
            await InitializeBrowserAsync(browser);
            browser.CoreWebView2.DocumentTitleChanged += (_, _) =>
                tab.Header = string.IsNullOrWhiteSpace(browser.CoreWebView2.DocumentTitle) ? "New Tab" : browser.CoreWebView2.DocumentTitle;
            browser.CoreWebView2.SourceChanged += (_, _) =>
            {
                if (Tabs.SelectedItem == tab) AddressBar.Text = browser.Source?.ToString() ?? string.Empty;
            };
            browser.CoreWebView2.NavigationStarting += (_, e) => RecordHistory(e.Uri);
            browser.CoreWebView2.DownloadStarting += (_, e) =>
            {
                StatusText.Text = $"Downloading: {Path.GetFileName(e.DownloadOperation.ResultFilePath)}";
            };
            browser.CoreWebView2.NewWindowRequested += (_, e) =>
            {
                e.Handled = true;
                NewTab(e.Uri);
            };
            browser.CoreWebView2.Navigate(url ?? _preferences.HomePage);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not initialize browser: " + ex.Message;
            tab.Header = "Browser unavailable";
        }
    }

    private async Task InitializeBrowserAsync(WebView2 browser)
    {
        var environment = await CoreWebView2Environment.CreateAsync(null, _profileFolder);
        await browser.EnsureCoreWebView2Async(environment);
        browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
        browser.CoreWebView2.Settings.IsBuiltInErrorPageEnabled = true;
        browser.CoreWebView2.Settings.IsScriptEnabled = _preferences.JavaScriptEnabled;
        browser.CoreWebView2.Settings.AreDevToolsEnabled = _preferences.DeveloperToolsEnabled;
    }

    private WebView2? ActiveBrowser() => Tabs.SelectedItem is TabItem tab ? tab.Tag as WebView2 : null;

    private void ShowBrowserPage()
    {
        SettingsPanel.Visibility = Visibility.Collapsed;
        HistoryPanel.Visibility = Visibility.Collapsed;
        BookmarksPanel.Visibility = Visibility.Collapsed;
        ShortcutsPanel.Visibility = Visibility.Collapsed;
        BrowserHost.Visibility = Visibility.Visible;
        BrowserHost.Children.Clear();
        if (ActiveBrowser() is WebView2 browser) BrowserHost.Children.Add(browser);
    }

    private void ShowInternalPage(InternalPage page)
    {
        BrowserHost.Visibility = Visibility.Collapsed;
        SettingsPanel.Visibility = page == InternalPage.Settings ? Visibility.Visible : Visibility.Collapsed;
        HistoryPanel.Visibility = page == InternalPage.History ? Visibility.Visible : Visibility.Collapsed;
        BookmarksPanel.Visibility = page == InternalPage.Bookmarks ? Visibility.Visible : Visibility.Collapsed;
        ShortcutsPanel.Visibility = page == InternalPage.Shortcuts ? Visibility.Visible : Visibility.Collapsed;
        AddressBar.Text = InternalPageRouter.ToAddress(page);
        if (page == InternalPage.History) _ = RefreshHistoryAsync();
        if (page == InternalPage.Bookmarks) _ = RefreshBookmarksAsync();
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        ShowBrowserPage();
        if (ActiveBrowser()?.CoreWebView2 is CoreWebView2 core) AddressBar.Text = core.Source;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        else if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void NewTabButton_Click(object sender, RoutedEventArgs e) => NewTab();
    private void Home_Click(object sender, RoutedEventArgs e) => NavigateTo(_preferences.HomePage);
    private void Back_Click(object sender, RoutedEventArgs e) { if (ActiveBrowser()?.CanGoBack == true) ActiveBrowser()!.GoBack(); }
    private void Forward_Click(object sender, RoutedEventArgs e) { if (ActiveBrowser()?.CanGoForward == true) ActiveBrowser()!.GoForward(); }
    private void Reload_Click(object sender, RoutedEventArgs e) => ActiveBrowser()?.Reload();
    private void DevTools_Click(object sender, RoutedEventArgs e) => ActiveBrowser()?.CoreWebView2?.OpenDevToolsWindow();

    private void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        if (Tabs.SelectedItem is not TabItem tab) return;
        if (tab.Tag is WebView2 browser)
        {
            BrowserHost.Children.Remove(browser);
            browser.Dispose();
        }
        Tabs.Items.Remove(tab);
        if (Tabs.Items.Count == 0) NewTab();
    }

    private async void Bookmark_Click(object sender, RoutedEventArgs e)
    {
        var core = ActiveBrowser()?.CoreWebView2;
        if (core == null) return;
        await _dataStore.AddBookmarkAsync(core.DocumentTitle, core.Source);
        StatusText.Text = "Bookmark saved";
    }

    private void History_Click(object sender, RoutedEventArgs e) => ShowInternalPage(InternalPage.History);
    private void Bookmarks_Click(object sender, RoutedEventArgs e) => ShowInternalPage(InternalPage.Bookmarks);
    private void Settings_Click(object sender, RoutedEventArgs e) => ShowInternalPage(InternalPage.Settings);
    private void Shortcuts_Click(object sender, RoutedEventArgs e) => ShowInternalPage(InternalPage.Shortcuts);

    private void Downloads_Click(object sender, RoutedEventArgs e)
    {
        var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        Directory.CreateDirectory(downloads);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = downloads, UseShellExecute = true });
    }

    private void AddressBar_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        var address = AddressBar.Text.Trim();
        if (address.Length == 0) return;
        if (InternalPageRouter.TryParse(address, out var page))
        {
            ShowInternalPage(page);
            return;
        }
        NavigateTo(AddressResolver.Resolve(address, _preferences.SearchEngine));
    }

    private void NavigateTo(string address)
    {
        if (ActiveBrowser()?.CoreWebView2 is not CoreWebView2 core)
        {
            NewTab(address);
            return;
        }
        ShowBrowserPage();
        AddressBar.Text = address;
        core.Navigate(address);
    }

    private void SearchEngineChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingPreferences || SearchEngineBox.SelectedItem is not ComboBoxItem item || item.Tag is not string engine) return;
        _preferences.SearchEngine = engine;
        SavePreferences();
    }

    private void SavePreferences_Click(object sender, RoutedEventArgs e)
    {
        var home = HomePageBox.Text.Trim();
        if (!Uri.TryCreate(home, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            StatusText.Text = "Home page must be an http or https address.";
            return;
        }
        _preferences.HomePage = uri.AbsoluteUri;
        SavePreferences();
        StatusText.Text = "Preferences saved";
    }

    private void PreferenceToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingPreferences || _preferences == null) return;
        _preferences.JavaScriptEnabled = JavaScriptToggle.IsChecked == true;
        _preferences.DeveloperToolsEnabled = DeveloperToolsToggle.IsChecked == true;
        foreach (TabItem tab in Tabs.Items)
        {
            if (tab.Tag is WebView2 browser && browser.CoreWebView2 is CoreWebView2 core)
            {
                core.Settings.IsScriptEnabled = _preferences.JavaScriptEnabled;
                core.Settings.AreDevToolsEnabled = _preferences.DeveloperToolsEnabled;
            }
        }
        SavePreferences();
    }

    private void ThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingPreferences || ThemeBox.SelectedItem is not ComboBoxItem item || item.Tag is not string theme) return;
        _preferences.Theme = theme;
        ApplyTheme();
        SavePreferences();
    }

    private void ApplyTheme()
    {
        var light = string.Equals(_preferences.Theme, "light", StringComparison.OrdinalIgnoreCase);
        var background = light
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(242, 244, 248))
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(9, 11, 16));
        Background = background;
        RootGrid.Background = background;
        SettingsPanel.Background = background;
        HistoryPanel.Background = background;
        BookmarksPanel.Background = background;
        ShortcutsPanel.Background = background;
    }

    private void ApplyPreferencesToControls()
    {
        _loadingPreferences = true;
        HomePageBox.Text = _preferences.HomePage;
        JavaScriptToggle.IsChecked = _preferences.JavaScriptEnabled;
        DeveloperToolsToggle.IsChecked = _preferences.DeveloperToolsEnabled;
        SelectComboByTag(SearchEngineBox, _preferences.SearchEngine);
        SelectComboByTag(ThemeBox, _preferences.Theme);
        _loadingPreferences = false;
    }

    private static void SelectComboByTag(ComboBox combo, string tag)
    {
        foreach (var item in combo.Items.OfType<ComboBoxItem>())
        {
            if (string.Equals(item.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = item;
                return;
            }
        }
    }

    private void SavePreferences()
    {
        try { _preferencesStore.Save(_preferences); }
        catch (IOException ex) { StatusText.Text = "Could not save preferences: " + ex.Message; }
    }

    private async Task RefreshHistoryAsync() => HistoryList.ItemsSource = await _dataStore.GetHistoryAsync();
    private async Task RefreshBookmarksAsync() => BookmarksList.ItemsSource = await _dataStore.GetBookmarksAsync();

    private void HistoryList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (HistoryList.SelectedItem is HistoryEntry entry) NavigateTo(entry.Url);
    }

    private void BookmarksList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (BookmarksList.SelectedItem is BookmarkEntry entry) NavigateTo(entry.Url);
    }

    private async void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        await _dataStore.ClearHistoryAsync();
        await RefreshHistoryAsync();
        StatusText.Text = "Browsing history cleared";
    }

    private async void ClearBookmarks_Click(object sender, RoutedEventArgs e)
    {
        await _dataStore.ClearBookmarksAsync();
        await RefreshBookmarksAsync();
        StatusText.Text = "Bookmarks cleared";
    }

    private void RecordHistory(string address)
    {
        if (Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            _ = _dataStore.AddHistoryAsync(uri.AbsoluteUri);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var modifiers = Keyboard.Modifiers;
        if ((modifiers & ModifierKeys.Control) != 0)
        {
            switch (e.Key)
            {
                case Key.L: AddressBar.Focus(); AddressBar.SelectAll(); e.Handled = true; break;
                case Key.T: NewTab(); e.Handled = true; break;
                case Key.W: CloseTab_Click(this, new RoutedEventArgs()); e.Handled = true; break;
                case Key.R: ActiveBrowser()?.Reload(); e.Handled = true; break;
                case Key.H: History_Click(this, new RoutedEventArgs()); e.Handled = true; break;
                case Key.D: Bookmark_Click(this, new RoutedEventArgs()); e.Handled = true; break;
            }
        }

        if ((modifiers & ModifierKeys.Alt) != 0 && e.Key == Key.Left && ActiveBrowser()?.CanGoBack == true)
        {
            ActiveBrowser()!.GoBack();
            e.Handled = true;
        }
        else if ((modifiers & ModifierKeys.Alt) != 0 && e.Key == Key.Right && ActiveBrowser()?.CanGoForward == true)
        {
            ActiveBrowser()!.GoForward();
            e.Handled = true;
        }
    }
}
