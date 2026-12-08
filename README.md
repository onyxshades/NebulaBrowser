# NebulaBrowser

Nebula is a Windows browser shell built with C#, WPF, and WebView2, with supporting C++ and Python components.

## Included

- Custom dark browser chrome with tabs, navigation rail, downloads-folder shortcut, and status area
- WebView2 tab creation, popup-to-tab handling, bookmarks, downloads and history
- Persistent home page, search engine, JavaScript, developer-tools and appearance preferences
- Built-in routes: `nebula://settings`, `nebula://history`, `nebula://bookmarks`, `nebula://shortcuts`
- Keyboard shortcuts for common browser actions
- SVG logo in `assets/nebula-logo.svg`
- C++17 native helper and optional local Python assistant

## Build on Windows

Install .NET 8 SDK, CMake, and Visual Studio C++ build tools. Ensure the WebView2 Runtime is installed.

```powershell
cmake -S native -B build/native -A x64
cmake --build build/native --config Release
dotnet restore NebulaBrowser.sln
dotnet build NebulaBrowser.sln --configuration Release
```

Run the WPF app with:

```powershell
dotnet run --project src/NebulaApp/NebulaApp.csproj
```

The Python assistant service is optional: `python python/nebula_service.py`.

## Documentation

- [Features and internal pages](docs/features.md)
- [Architecture](docs/architecture.md)
- [Keyboard shortcuts](docs/shortcuts.md)

MIT licensed.
