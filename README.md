# NebulaBrowser

Nebula is an original dark gaming-inspired browser shell for Windows.

## Features

- High-density tabbed WebView2 interface
- Custom Nebula navigation rail
- Search engine selection
- JavaScript and developer tools controls
- Clearable history
- `nebula://settings` and `nebula://history` pages
- Original SVG brand asset in `assets/nebula-logo.svg`
- C++ native address helper
- Optional Python assistant service

## Build

```powershell
cmake -S native -B build/native -A x64
cmake --build build/native --config Release
copy build/native/Release/Nebula.Native.dll src/NebulaApp/bin/Release/net8.0-windows/
dotnet run --project src/NebulaApp/NebulaApp.csproj
```

MIT licensed.
