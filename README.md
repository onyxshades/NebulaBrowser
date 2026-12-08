# NebulaBrowser

Nebula is a modern Chromium browser shell for Windows with a compact gaming-inspired interface:

- Dark, high-density tab and navigation layout
- WebView2/Chromium page rendering
- Tabs, popup handling and downloads
- Search or direct navigation from the address bar
- Back, forward, reload and developer tools
- Temporary profile mode
- Local bookmark and history storage
- C++ URL helper and optional Python suggestion service

## Build

Requires Windows, Visual Studio C++ build tools, CMake and the .NET 8 SDK.

```powershell
cmake -S native -B build/native -A x64
cmake --build build/native --config Release
copy build/native/Release/Nebula.Native.dll src/NebulaApp/bin/Release/net8.0-windows/
dotnet run --project src/NebulaApp/NebulaApp.csproj
```

The interface is an original Nebula design inspired by the style of modern gaming browsers. It is not affiliated with Opera GX or any other browser vendor.

## Stack

- C# / WPF / WebView2
- C++17 native URL helper
- Python 3 local assistant

MIT licensed.
