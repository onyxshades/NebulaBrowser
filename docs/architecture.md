# Architecture

Nebula is a Windows WPF application with WebView2 for web rendering. The desktop shell owns tab state and internal pages; Chromium does the page rendering.

- `MainWindow.xaml` defines the application chrome and internal-page views.
- `MainWindow.xaml.cs` wires browser tabs, keyboard shortcuts and view navigation.
- `Models/` contains persisted user preferences and browsing records.
- `Services/PreferencesStore.cs` and `BrowserDataStore.cs` persist local state as JSON with atomic replacement.
- `AddressResolver.cs` turns address-bar text into a website URL or search URL.
- `InternalPageRouter.cs` dispatches the `nebula://` pages supported by the shell.
- `assets/nebula-logo.svg` is the scalable Nebula brand artwork.

The native C++ helper and optional Python assistant remain separate components; the WPF app does not require the Python service to start.
