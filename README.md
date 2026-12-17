<p align="center">
  <img src="docs/images/logo.png" alt="MotiWall Logo" width="128" />
</p>

<h1 align="center">MotiWall</h1>

<p align="center">
  A lightweight, extensible Windows live wallpaper and desktop enhancement engine<br/>
  <b>English</b> | <a href="README.zh-CN.md">简体中文</a>
</p>

> **Open Source Attribution**
>
> **MotiWall** is a customized fork based on **[Lively Wallpaper](https://github.com/rocksdanister/lively)** by [rocksdanister](https://github.com/rocksdanister), licensed under the **GNU General Public License v3.0 (GPL-3.0)**. Original [LICENSE](LICENSE) and copyright notices are preserved.

---

## Key Features

- **Flexible Live Wallpapers**: Supports interactive HTML5 / WebGL webpages (WebView2 / CefSharp), videos & GIFs (WMF / VLC / libVlc / MPV), and Windows screensaver mode.
- **Built-in Gallery (No Login Required)**:
  - Browse and search **Wallhaven** (`sorting=toplist`, keyword search) and **Bing** featured wallpapers.
  - One-click download and automatic import into your local wallpaper library.
- **Background Wallpaper Cache Service**:
  - Automatically syncs Bing daily wallpapers (last 8 days, 1920x1080) and Wallhaven popular categories (`All`, `General`, `Anime`, `People`) every 4 hours into `custom-wallpapers/cache/` for instant switching.
- **Custom Dual-Timezone Clock & Weather Wallpapers** (`custom-wallpapers/`):
  - `desktop-clock.html` (compact top-right desktop clock) & `dual-clock.html` (centered screensaver clock).
  - Powered by **Open-Meteo** weather & geocoding APIs with preset/custom city selection and 30-minute local caching.
  - Pure HTML control panel for seamless desktop interaction (timezones, weather cities, and Bing/Wallhaven backgrounds).
- **One-Click Plugin Installer**:
  - Automatically downloads and extracts optional `mpv` and `libVlc` backends directly inside **Settings → Wallpaper**.

---

## Screenshots

**Desktop Dual-Timezone Clock + Real-Time Weather + Cached Bing Wallpaper:**

![MotiWall Desktop Preview](docs/images/desktop-preview.jpg)

**Local Wallpaper Library:**

![MotiWall Library](docs/images/library-preview.png)

**Built-in Gallery — Wallhaven Popular & Search:**

![MotiWall Gallery Wallhaven](docs/images/gallery-wallhaven.jpg)

**Built-in Gallery — Bing Featured Wallpapers:**

![MotiWall Gallery Bing](docs/images/gallery-bing.jpg)

---

## Download

Download the latest portable release from **[Releases](https://github.com/tonychen5577-tech/MotiWall/releases)** (e.g. `MotiWall-v1.0.0-win-x64.zip`), extract, and run `MotiWall.exe`.

---

## Build from Source

### Prerequisites
- Windows 10 / 11 (x64)
- Visual Studio 2022 / 2026 with **.NET desktop development** & **WinUI application development** workloads
- **.NET 9.0 SDK** & **.NET Framework 4.7.2 Developer Pack**

### One-Click Portable Build
```powershell
powershell -ExecutionPolicy Bypass -File "scripts\build-portable.ps1" -Launch
```

For an optimized Release build:
```powershell
powershell -ExecutionPolicy Bypass -File "scripts\build-portable.ps1" -Configuration Release -Launch
```
Output executable: `dist\MotiWall\MotiWall.exe`

---

## License

This project is licensed under the **GPL-3.0 License** — see [LICENSE](LICENSE) for details.
