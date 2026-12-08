# NebulaBrowser

Nebula is a modern browser shell powered by Microsoft Edge WebView2, with:

- Tabs, address/search bar, back, forward, reload and stop
- Chromium downloads and popups
- Built-in history and bookmark storage
- Incognito session mode
- Automatic Bing search for non-URL queries
- A C++ native helper for URL normalization and navigation scoring
- A dependency-free Python assistant service for local suggestions and health checks

## Build (Windows)

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/) and Visual Studio C++ build tools.
2. Build the native library:

```powershell
cmake -S native -B build/native
cmake --build build/native --config Release
copy build/native/Release/Nebula.Native.dll src/NebulaApp/bin/Debug/net8.0-windows/
```

3. Run Nebula:

```powershell
dotnet run --project src/NebulaApp/NebulaApp.csproj
```

The Python service is optional:

```powershell
python python/nebula_service.py
```

The browser can be run without WebView2 Runtime if Microsoft Edge is already installed.

## Project layout

- `src/NebulaApp` - C# WPF browser shell
- `native` - C++17 native helper library
- `python` - Python local assistant HTTP service
- `NebulaBrowser.sln` - Visual Studio solution

MIT licensed.