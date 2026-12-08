# Nebula user interface

## Internal pages

Nebula handles a small set of browser-owned routes inside the desktop shell:

- `nebula://settings` — startup URL, search engine, JavaScript, devtools, theme and local-data controls
- `nebula://history` — locally stored recent HTTP(S) visits
- `nebula://bookmarks` — locally stored bookmarks
- `nebula://shortcuts` — keyboard shortcut reference

Unknown `nebula://` routes are not passed to the operating system. Ordinary input is resolved to HTTP(S) navigation or a search query.

## Local data

Preferences, bookmarks and history are saved under `%LOCALAPPDATA%/NebulaBrowser`. The history list is capped at 1,000 entries. The browser uses the installed WebView2 runtime for web content.
