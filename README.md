# MotiWall

**MotiWall** is a lightweight, extensible Windows live wallpaper and desktop enhancement engine built on .NET 9 and WinUI 3.

> **Open Source Attribution**
>
> MotiWall is a customized fork based on **[Lively Wallpaper](https://github.com/rocksdanister/lively)** by [rocksdanister](https://github.com/rocksdanister) ([livelywallpaper.net](https://livelywallpaper.net)), licensed under the **GNU General Public License v3.0 (GPL-3.0)**. Original [LICENSE](LICENSE) and copyright notices are preserved.

---

## Key Features

- **Flexible Live Wallpapers**: Supports interactive HTML5/WebGL webpages (WebView2 / CefSharp), videos/GIFs (WMF / VLC / libVlc / MPV), and desktop screensavers.
- **Built-in Gallery (No Login Required)**:
  - Browse and search **Wallhaven** popular wallpapers (`sorting=toplist`, keyword search) and **Bing** featured daily wallpapers.
  - One-click download and automatic import into your local wallpaper library.
- **Background Wallpaper Cache Service**:
  - Automatically syncs Bing daily wallpapers (last 8 days, 1920x1080) and Wallhaven popular categories (`All`, `General`, `Anime`, `People`) every 4 hours into `custom-wallpapers/cache/`.
- **Custom Dual-Timezone Clock & Weather Wallpapers** (`custom-wallpapers/`):
  - `desktop-clock.html` & `dual-clock.html`: Compact dual-timezone desktop & screensaver clocks with Open-Meteo real-time weather, preset/custom city selection (e.g., Kunshan, Suzhou, Shanghai, Los Angeles), and instant local cached Bing/Wallhaven switching.
- **One-Click Plugin Installer**:
  - Automatically downloads and extracts optional video/GIF backends (`mpv`, `libVlc`) directly inside **Settings → Wallpaper**.

---

## Build & Run

### Prerequisites
- Windows 10/11 (x64)
- Visual Studio 2022/2026 with **.NET desktop development** & **WinUI application development** workloads
- **.NET 9.0 SDK** & **.NET Framework 4.7.2 Developer Pack**

### One-Click Portable Build
Run the build script from the repository root:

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
