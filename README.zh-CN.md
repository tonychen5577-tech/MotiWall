<p align="center">
  <img src="docs/images/logo.png" alt="MotiWall Logo" width="128" />
</p>

<h1 align="center">MotiWall</h1>

<p align="center">
  轻量、可扩展的 Windows 动态壁纸与桌面增强引擎<br/>
  <a href="README.md">English</a> | <b>简体中文</b>
</p>

> **开源声明**
>
> **MotiWall** 基于开源项目 **[Lively Wallpaper](https://github.com/rocksdanister/lively)**（作者 [rocksdanister](https://github.com/rocksdanister)）进行深度定制开发，遵循 **GNU General Public License v3.0 (GPL-3.0)** 开源协议，完整保留原版 [LICENSE](LICENSE) 与版权声明。

---

## 核心特性

- **多格式动态壁纸支持**：支持交互式 HTML5 / WebGL 网页（WebView2 / CefSharp）、视频与 GIF（WMF / VLC / libVlc / MPV）以及桌面屏保模式。
- **免登录内置图库（Gallery）**：
  - 接入 **Wallhaven** 热门榜（`sorting=toplist`、支持关键词搜索）与 **Bing 必应精选** 接口。
  - 点击壁纸卡片即可流式下载高清原图，并自动导入本地壁纸库直接应用。
- **后台静默壁纸缓存服务**：
  - 启动时及每 4 小时自动拉取近 8 天必应 `1920x1080` 高清壁纸，以及 Wallhaven 热门分类（全部 / 综合风景 / 动漫二次元 / 人物写真），缓存至 `custom-wallpapers/cache/`，切换壁纸零延迟。
- **自制双时区时钟与实时天气壁纸**（`custom-wallpapers/`）：
  - `desktop-clock.html`（桌面右上角紧凑时钟）与 `dual-clock.html`（屏保居中时钟）。
  - 接入免费 **Open-Meteo** 气象与地理编码接口，支持预设/自定义城市天气（如昆山、苏州、上海、北京、洛杉矶等），每 30 分钟静默刷新并本地缓存。
  - 支持在纯 HTML 面板中一键切换时区、天气城市与必应/Wallhaven 分类壁纸。
- **插件一键自动下载安装**：
  - 在 **设置 → 壁纸** 中选择未安装的 `mpv` 或 `libVlc` 时，可直接点击 **一键下载安装** 自动拉取并解压到 `plugins\` 目录，无需跳转浏览器手动配置。

---

## 效果预览

**桌面双时区时钟 + 实时天气 + 必应高清缓存壁纸：**

![MotiWall 桌面效果](docs/images/desktop-preview.jpg)

**MotiWall 主界面壁纸库：**

![MotiWall 壁纸库](docs/images/library-preview.png)

**内置图库 — Wallhaven 热门壁纸（支持关键词搜索与无限加载）：**

![MotiWall 图库 Wallhaven](docs/images/gallery-wallhaven.jpg)

**内置图库 — 必应精选壁纸（近 8 天高清每日壁纸一键导入）：**

![MotiWall 图库 必应精选](docs/images/gallery-bing.jpg)

---

## 下载与使用

前往 **[Releases](https://github.com/tonychen5577-tech/MotiWall/releases)** 下载最新绿色压缩包（如 `MotiWall-v1.0.0-win-x64.zip`），解压后直接运行 `MotiWall.exe` 即可。

---

## 从源码编译

**环境要求：**
- Windows 10 / 11 (x64)
- Visual Studio 2022 / 2026（勾选 `.NET 桌面开发` 与 `WinUI 应用程序开发` 工作负载）
- `.NET 9.0 SDK` 与 `.NET Framework 4.7.2 Developer Pack`

**一键编译并生成绿色版：**
```powershell
powershell -ExecutionPolicy Bypass -File "scripts\build-portable.ps1" -Launch
```
如需编译 `Release` 版本：
```powershell
powershell -ExecutionPolicy Bypass -File "scripts\build-portable.ps1" -Configuration Release -Launch
```
输出主程序路径：`dist\MotiWall\MotiWall.exe`

---

## 开源协议

本项目采用 **GPL-3.0 协议** 开源，详情请查看 [LICENSE](LICENSE)。
