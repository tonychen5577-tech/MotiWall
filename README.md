<div align="center">
  <img src="docs/motiwalls-site/images/logo.png" alt="MotiWalls Logo" width="88" />
  <h1>MotiWalls</h1>
  <p><strong>100% Native Single-Process Dynamic Wallpaper Engine &amp; Engineering Desktop Workbench for Windows 10 / 11</strong></p>

  <p>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/releases/latest"><img src="https://img.shields.io/badge/Version-v2.0.11-0f172a?style=flat-square" alt="Version v2.0.11" /></a>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/releases"><img src="https://img.shields.io/endpoint?url=https%3A%2F%2Fdl.motiwalls.com%2F_badge&style=flat-square" alt="Total Downloads" /></a>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/stargazers"><img src="https://img.shields.io/github/stars/tonychen5577-tech/MotiWalls?style=flat-square&label=Stars&color=eab308" alt="GitHub Stars" /></a>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/releases/latest"><img src="https://img.shields.io/github/release-date/tonychen5577-tech/MotiWalls?style=flat-square&label=Updated&color=0d9488" alt="Release Date" /></a>
    <img src="https://img.shields.io/badge/Freeware-No%20Ads-10b981?style=flat-square" alt="Freeware No Ads" />
    <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20x64-2563eb?style=flat-square" alt="Windows 10/11 x64" />
    <img src="https://img.shields.io/badge/Languages-8%20Live%20Switch-059669?style=flat-square" alt="8 Languages" />
    <img src="https://img.shields.io/badge/Runtime-Self--Contained-7c3aed?style=flat-square" alt="Self-Contained" />
    <a href="https://motiwalls.com/"><img src="https://img.shields.io/badge/Website-motiwalls.com-ea580c?style=flat-square" alt="Website" /></a>
  </p>

  <p>
    <strong>English</strong> |
    <a href="README.zh-CN.md">简体中文</a> |
    <a href="https://motiwalls.com/">Official Website</a> |
    <a href="https://motiwalls.com/wallpapers/">4K Wallpapers</a> |
    <a href="https://motiwalls.com/changelog/">Changelog</a>
  </p>

  <img src="docs/github-assets/v2-desktop-en.jpg" alt="MotiWalls Desktop Hub Panorama" width="100%" />
</div>

---

## Download v2.0.11 (Windows 10 / 11 x64)

Self-contained native executable — **no external .NET runtime installation required**.

| Edition | Size | Description | Download |
| :--- | :--- | :--- | :--- |
| **Standard Installer** *(Recommended)* | `80.4 MB` | Clean Windows installer with Start Menu &amp; auto-update support | [MotiWall-Setup-v2.0.11-x64.exe](https://dl.motiwalls.com/MotiWall-Setup-v2.0.11-x64.exe) |
| **Portable ZIP** | `101.2 MB` | Zero-install archive, extract and run anywhere | [MotiWall-v2.0.11-win-x64.zip](https://dl.motiwalls.com/MotiWall-v2.0.11-win-x64.zip) |
| **GitHub Releases** | — | All historical releases &amp; checksums | [Latest Release](https://github.com/tonychen5577-tech/MotiWalls/releases/latest) |

---

## What's New in v2.0.11

- **Windows 10 Compatibility (`.NET 8` LTS)**: Switched the self-contained runtime to `.NET 8` LTS to fix `0xC0000602` startup crashes on older Windows 10 builds, added pre-WPF startup error guarding, and default-show main window on direct launch.
- **Win11 24H2+ Desktop Icon &amp; Right-Click Guard**: Waits for Explorer's desktop icon layer on boot, blocks accidental Z-order elevation on desktop clicks via `WndProc`, and keeps a lightweight background guard.
- **Dead-Proxy Fallback &amp; Gallery Thumbnails**: Automatically falls back to direct connection when a stale local proxy refuses connection, and routes all gallery thumbnails through `NetworkHelper`.
- **Online Gallery &amp; Workbench Slideshow**: Split `ANSV Original` (`ansv:emlab`) subcategory under `ANSV Curated`, synced all 16 two-level online categories with first-image preview thumbnails to Workbench slideshow, and unified Hub/Workbench intervals.

---

## Interface Showcase

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/v2-workbench-en.png" alt="Workbench Control Panel" width="100%" /><br />
      <strong>Workbench Control Panel</strong><br />
      <sub>Toggle 9 desktop modules, theme accent colors, slideshow intervals &amp; pure view</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/v2-gallery-en.png" alt="4K Online &amp; Local Gallery" width="100%" /><br />
      <strong>Local Library &amp; Online 4K Gallery</strong><br />
      <sub>18 bundled 4K wallpapers + ANSV Lab, Bing 4K, Wallhaven &amp; 360 curated feeds</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/v2-settings-en.png" alt="Settings &amp; Smart Pause" width="100%" /><br />
      <strong>System Settings &amp; Auto-Pause</strong><br />
      <sub>Auto-start, 8-language hot-switch, fullscreen/game auto-pause &amp; one-click updates</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/showcase-notes-en.png" alt="Desktop Hub Widgets" width="100%" /><br />
      <strong>Persistent Engineering Widgets</strong><br />
      <sub>Sticky notes, todo checklists, Pomodoro timer, calendar &amp; quick bookmarks</sub>
    </td>
  </tr>
</table>

---

## 4 Real-Time 3D Physics Scenes (LIVE 3D)

Built-in WebGL / RK4 physics scenes rendered smoothly behind your desktop icons and automatically paused when fullscreen CAD, solvers, or games are active:

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-earth.gif?v=20261226" alt="3D Earth Magnetosphere" width="100%" /><br />
      <strong>3D Earth &amp; Magnetosphere</strong><br />
      <sub>Real-time dipole magnetic field lines &amp; solar wind particles</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-wave.gif?v=20261226" alt="Deep-Sea Fluid Particle Wave" width="100%" /><br />
      <strong>Deep-Sea Fluid Particle Wave</strong><br />
      <sub>Coherent harmonic wave field responding to cursor motion</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-lorenz.gif" alt="Lorenz Chaotic Attractor" width="100%" /><br />
      <strong>Lorenz Chaotic Attractor</strong><br />
      <sub>Continuous RK4 integration of glowing phase-space trajectories</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-orbit.gif?v=20261226" alt="3D Orbital Resonance" width="100%" /><br />
      <strong>3D Orbital Resonance</strong><br />
      <sub>8-planet dark-space gravitational resonance with asteroid belt &amp; parallax</sub>
    </td>
  </tr>
</table>

> [!TIP]
> **Continuously Updated · Assets &amp; Ideas Welcome!**  
> Both **real-time 3D dynamic scenes** and **4K static wallpapers** are continuously updated. If you have great visual assets, physics/engineering scene concepts, or creative ideas, feel free to submit them via [GitHub Issues](https://github.com/tonychen5577-tech/MotiWalls/issues) or email us at [`support@ansv.net`](mailto:support@ansv.net)!

- **Unified Canvas**: Also supports MP4/WebM video loops, 4K static images, and customizable multi-image slideshows without restarting the engine.

---

## 9 Engineering Desktop Hub Modules

1. **Dual-Timezone Clock &amp; Live Weather** — Local + secondary timezone clock with real-time city weather.
2. **Non-Admin Hardware Telemetry** — CPU/GPU temperature &amp; load, RAM usage, disk I/O, and multi-NIC upload/download speed without requiring UAC elevation.
3. **ANSV Solver/Build Watcher &amp; Engineering Toolkit** — Monitors running `MATLAB`, `Ansys Maxwell`, `Fluent`, `COMSOL`, `HFSS`, `MAPDL`, `Python`, and `MSBuild` processes, plus **29 motor/electromagnetic unit conversions** and **live FX rates**.
4. **Persistent Sticky Notes &amp; Todo Checklist** — Auto-saved locally across updates and restarts.
5. **Music Controls (SMTC) &amp; 32-Band Audio Spectrum** — Real-time WASAPI loopback visualizer synced with Windows media playback.
6. **Focus Pomodoro Timer** — Built-in `25m / 5m / 45m` presets for deep work.
7. **Monthly Calendar &amp; Milestone Countdown** — Track deadlines and project milestones right on your desktop.
8. **Custom Quick Bookmarks Bar** — One-click project/web links with Edit/Done lock protection against accidental deletion.
9. **Daily Engineering Quotes** — Localized daily inspiration with **1-click Pure View** to hide all widgets when you want an unobstructed wallpaper.

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/showcase-converter-en.png" alt="29 EM Unit Conversions" width="100%" /><br />
      <sub>29 Motor &amp; Electromagnetic Unit Conversions</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/showcase-fx-en.png" alt="Live FX Rates &amp; Telemetry" width="100%" /><br />
      <sub>Live FX Rates &amp; Solver Process Watcher</sub>
    </td>
  </tr>
</table>

---

## 8-Language Live Hot-Switching

Switch UI and Desktop Hub languages instantly without restarting:

| Language | Code | Status |
| :--- | :--- | :--- |
| English | `en` | Full Support |
| 简体中文 | `zh-CN` | Full Support |
| 繁體中文 | `zh-TW` | Full Support |
| 日本語 | `ja` | Full Support |
| 한국어 | `ko` | Full Support |
| Deutsch | `de` | Full Support |
| Français | `fr` | Full Support |
| Español | `es` | Full Support |

---

## License &amp; Copyright

© 2026–2027 **ANSV.NET** (Tony Chen). All Rights Reserved.  
MotiWalls is distributed as free closed-source software for personal and engineering desktop use. Commercial redistribution or repackaging of bundled assets is prohibited without permission.
