<p align="center">
  <img src="docs/motiwalls-site/images/logo.png" alt="MotiWall Logo" width="112" />
</p>

<h1 align="center">MotiWall</h1>

<p align="center">
  免费开源 Windows 动态壁纸桌面软件与工程师桌面工作台<br/>
  <a href="README.md">English</a> | <b>简体中文</b><br/><br/>
  <a href="https://motiwalls.com/"><b>官方网站 (motiwalls.com)</b></a> ·
  <a href="https://github.com/tonychen5577-tech/MotiWall/releases/tag/v1.0.0"><b>下载 v1.0.0</b></a> ·
  <a href="https://ansv.net/posts/motiwall-desktop-workbench/"><b>发布博文</b></a> ·
  <a href="https://ansv.net/simulations/"><b>ANSV 在线仿真</b></a>
</p>

> **开源声明**
>
> **MotiWall** 基于开源项目 **[Lively Wallpaper](https://github.com/rocksdanister/lively)**（作者 [rocksdanister](https://github.com/rocksdanister)）深度定制开发，遵循 **GNU General Public License v3.0 (GPL-3.0)** 开源协议，完整保留原版 [LICENSE](LICENSE) 与版权声明。

---

## 桌面实景预览

![MotiWall 桌面全景实景](docs/motiwalls-site/images/showcase-panorama.png)

| 工作台 + 硬件遥测 + 歌词 | 扩展设置面板 | 29 组工程单位换算 |
| :---: | :---: | :---: |
| ![工作台](docs/motiwalls-site/images/showcase-desktop.png) | ![扩展设置](docs/motiwalls-site/images/showcase-settings.png) | ![单位换算](docs/motiwalls-site/images/showcase-converter.png) |

---

## 核心功能

- **仿真 / 编译进程守望**：实时监控 `matlab, fluent, maxwell, hfss, comsol, mapdl, python, msbuild` 等自定义进程关键词，桌面直接显示 `待命 / 运行中 / 已完成` 与累计耗时。
- **29 组电机与机械工程单位换算**：支持 `Gs ↔ mT`、`kOe ↔ kA/m`、`gf·cm ↔ mN·m`、`V/krpm ↔ N·m/A`、`RPM ↔ rad/s`、`MPa ↔ psi`、`dB` 等双向一键换算，并可一键呼出 Windows 系统计算器。
- **硬件负载与多网卡监控**：实时展示 CPU 占用与温度、GPU 负载、内存占用、多网卡/VPN 上下行网速及磁盘剩余空间与 I/O 吞吐。
- **全球双时区与城市天气**：接入 `Open-Meteo` 气象接口，支持自动定位或中英文城市搜索，支持单/双时区切换。
- **音乐控制、歌词与待办便签**：桌面同步显示歌曲与歌词、可开关音频频谱（省 GPU），内置持久化待办便签。
- **自由拖拽、自动吸附与隐身锁定**：默认靠右等距排布且锁定隐身；解锁后支持自由拖动、`8px` 网格与等间距自动吸附对齐。
- **极低资源占用与全屏自动休眠**：全屏运行游戏、CAD 或仿真软件时自动暂停壁纸；支持 MPV 硬件加速视频、WebView2 交互式网页、3D 景深视差、任务栏透明/自适应与屏保模式。
- **360 / Bing 壁纸自动轮换**：支持定时切换壁纸，内置 **ANSV 模式 / 通用模式** 与 **中文 / EN** 实时切换，支持开机自启动与 GitHub 在线增量更新。

---

## 下载与使用（Windows 10 / 11 x64 绿色免安装）

| 版本 | 体积 | 适用场景 | 高速直链下载（推荐） | GitHub / 百度网盘（码 `ANSV`） |
| :--- | :---: | :--- | :--- | :--- |
| **零依赖绿色版** | ~252 MB | 未安装 .NET 9 的电脑 / 公司受管控电脑 / 无管理员权限（内置 .NET 9，解压即用） | [MotiWall-v1.0.3-win-x64.zip](https://dl.motiwalls.com/MotiWall-v1.0.3-win-x64.zip) | [GitHub](https://github.com/tonychen5577-tech/MotiWall/releases/download/v1.0.3/MotiWall-v1.0.3-win-x64.zip) · [网盘](https://pan.baidu.com/s/1bAeDSilgg8hvUMad1JP--Q?pwd=ANSV) |
| **精简便携版** | ~139 MB | 已安装 .NET 9 运行时的个人电脑（体积更小，缺 .NET 9 时首次打开自动弹窗引导安装） | [MotiWall-v1.0.3-win-x64-lite.zip](https://dl.motiwalls.com/MotiWall-v1.0.3-win-x64-lite.zip) | [GitHub](https://github.com/tonychen5577-tech/MotiWall/releases/download/v1.0.3/MotiWall-v1.0.3-win-x64-lite.zip) · [网盘](https://pan.baidu.com/s/1C3YNbtnh2a8FbDMmXu-GpA?pwd=ANSV) |

解压到固定目录后直接双击 `MotiWall.exe` 运行；更多图文操作与自制视频/仿真壁纸教程请访问官网 **[https://motiwalls.com/](https://motiwalls.com/)** 或查看 [自制壁纸指南](docs/motiwall-diy-wallpaper-guide.md)。

---

## 官网与技术支持

- **官方网站**：https://motiwalls.com/
- **ANSV 仿真平台**：https://ansv.net/ · [在线仿真](https://ansv.net/simulations/) · [技术知识库](https://ansv.net/knowledge-base/)
- **问题反馈**：[GitHub Issues](https://github.com/tonychen5577-tech/MotiWall/issues) 或发送邮件至 `support@ansv.net`
