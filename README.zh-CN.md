<div align="center">
  <img src="docs/motiwalls-site/images/logo.png" alt="MotiWalls Logo" width="88" />
  <h1>MotiWalls</h1>
  <p><strong>100% 全自研单进程原生 Windows 10 / 11 动态壁纸引擎与工程师桌面工作台</strong></p>

  <p>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/releases/latest"><img src="https://img.shields.io/badge/版本-v2.0.16-0f172a?style=flat-square" alt="Version v2.0.16" /></a>
    <a href="https://apps.microsoft.com/detail/9PPLM3W887WZ?ocid=motiwalls_github"><img src="https://img.shields.io/badge/Microsoft%20Store-9PPLM3W887WZ-0078d4?style=flat-square&logo=windows" alt="Microsoft Store" /></a>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/releases"><img src="https://img.shields.io/endpoint?url=https%3A%2F%2Fdl.motiwalls.com%2F_badge%3Flang%3Dzh&style=flat-square" alt="全渠道下载" /></a>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/stargazers"><img src="https://img.shields.io/github/stars/tonychen5577-tech/MotiWalls?style=flat-square&label=Stars&color=eab308" alt="GitHub Stars" /></a>
    <a href="https://github.com/tonychen5577-tech/MotiWalls/releases/latest"><img src="https://img.shields.io/github/release-date/tonychen5577-tech/MotiWalls?style=flat-square&label=%E6%9C%80%E8%BF%91%E6%9B%B4%E6%96%B0&color=0d9488" alt="最近更新" /></a>
    <img src="https://img.shields.io/badge/%E5%85%8D%E8%B4%B9%E7%BA%AF%E5%87%80-%E6%97%A0%E5%B9%BF%E5%91%8A-10b981?style=flat-square" alt="免费纯净 无广告" />
    <img src="https://img.shields.io/badge/系统-Windows%2010%20%2F%2011%20x64-2563eb?style=flat-square" alt="Windows 10/11 x64" />
    <img src="https://img.shields.io/badge/语言-8%20国语言热切换-059669?style=flat-square" alt="8 Languages" />
    <img src="https://img.shields.io/badge/运行环境-免配置自包含-7c3aed?style=flat-square" alt="Self-Contained" />
    <a href="https://motiwalls.com/zh/"><img src="https://img.shields.io/badge/官网-motiwalls.com-ea580c?style=flat-square" alt="Website" /></a>
  </p>

  <p>
    <strong>简体中文</strong> |
    <a href="README.md">English</a> |
    <a href="https://motiwalls.com/zh/">官方网站</a> |
    <a href="https://motiwalls.com/zh/wallpapers/">4K 壁纸库</a> |
    <a href="https://motiwalls.com/zh/changelog/">更新日志</a>
  </p>

  <img src="docs/github-assets/v2-desktop-zh.jpg" alt="MotiWall 桌面工作台全景" width="100%" />
</div>

---

## 下载 v2.0.16（Windows 10 / 11 64位）

均已内置自包含运行库，**开箱即用，无需额外安装 .NET 环境**。

| 版本 | 体积 | 说明 | 下载链接 |
| :--- | :--- | :--- | :--- |
| **Microsoft Store 商店版** *（官方）* | `103.2 MB` | 微软商店一键安装，支持自动托管更新 | [前往 Microsoft Store 获取](https://apps.microsoft.com/detail/9PPLM3W887WZ?ocid=motiwalls_github) |
| **标准安装包** *（推荐）* | `80.4 MB` | 标准安装向导，支持开始菜单、开机自启与自动增量更新 | [MotiWall-Setup-v2.0.16-x64.exe](https://dl.motiwalls.com/MotiWall-Setup-v2.0.16-x64.exe) |
| **绿色便携免安装版** | `101.2 MB` | 解压即用，不写入系统安装目录 | [MotiWall-v2.0.16-win-x64.zip](https://dl.motiwalls.com/MotiWall-v2.0.16-win-x64.zip) |
| **GitHub 发布页** | — | 历史版本与完整发行说明 | [查看最新版本](https://github.com/tonychen5577-tech/MotiWalls/releases/latest) |

---

## v2.0.16 最新更新亮点

- **Win11 原生亚克力磨砂与透明度滑块**：新增 Win11 实时亚克力毛玻璃与 `0%–100%` 实时透明度调节滑块（默认 `45%`），支持随时切回纯净实色主题，全面统一 `14px` 卡片间距。
- **桌面 Hub 稳定性与双向实时联动**：排除自身窗口误触发全屏暂停、消除挂起黑屏隐患并新增 `ProcessFailed` 渲染进程自愈；工作台与桌面 Hub 组件开关双向实时同步，修复 5 张以上卡片压缩时间卡片高度问题。
- **壁纸库引导与智能均匀轮播**：壁纸库新增「ANSV 静态图 · 在线随机」卡片与「+ 轮播 / ✓ 轮播中」角标，在线图库新增「+ 轮播」一键入列；混播按动态数 `3×` 自适应展开在线槽位均匀插播并持久化断点续播进度。
- **礼貌自启询问与商店工程软件入口**：首次启动弹窗询问开机自启、首次关闭引导托盘位置；第三方图库与 ANSV 外链适配 8 国语言；设置页「关于」新增「线圈仿真软件（Microsoft Store）」入口。

---

## 界面实拍展示

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/v2-workbench-zh.png" alt="工作台控制面板" width="100%" /><br />
      <strong>「工作台」控制面板</strong><br />
      <sub>一键开关 9 大桌面组件、自定义主题强调色、轮播间隔与纯净看图</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/v2-gallery-zh.png" alt="本地与在线 4K 图库" width="100%" /><br />
      <strong>「本地壁纸库」与「在线 4K 图库」</strong><br />
      <sub>内置 18 张 ANSV 4K 精选 + Bing 每日 4K / Wallhaven / 360 高清图库</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/v2-settings-zh.png" alt="系统设置与智能休眠" width="100%" /><br />
      <strong>系统设置与全屏智能休眠</strong><br />
      <sub>8 国语言热切换、开机静默启动、全屏/游戏自动暂停与一键检查更新</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/showcase-notes.png" alt="桌面工作台组件" width="100%" /><br />
      <strong>持久化桌面效率组件</strong><br />
      <sub>桌面便签、待办清单、番茄钟、月历倒数日与快捷书签栏</sub>
    </td>
  </tr>
</table>

---

## 4 大实时 3D 物理动态场景（LIVE 3D）

内置 WebGL / RK4 物理仿真壁纸，在桌面图标底层丝滑运行；当全屏运行 CAD、仿真求解器或游戏时自动休眠释放 GPU/CPU：

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-earth.gif?v=20261226" alt="3D 地球与磁层" width="100%" /><br />
      <strong>3D 地球与磁层</strong><br />
      <sub>实时偶极子磁感线与太阳风粒子流仿真</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-wave.gif?v=20261226" alt="深海流体粒子波" width="100%" /><br />
      <strong>深海流体粒子波</strong><br />
      <sub>随桌面鼠标移动产生细腻波纹响应的双源谐波干涉场</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-lorenz.gif" alt="洛伦兹混沌吸引子" width="100%" /><br />
      <strong>洛伦兹混沌吸引子</strong><br />
      <sub>基于 RK4 数值积分实时演算的发光混沌相空间轨迹</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/live-orbit.gif?v=20261226" alt="3D 行星轨道共振" width="100%" /><br />
      <strong>3D 行星轨道共振</strong><br />
      <sub>8 大行星暗夜星系引力共振仿真，含小行星带与视差交互</sub>
    </td>
  </tr>
</table>

> [!TIP]
> **动态场景与静态壁纸持续更新 · 欢迎提供素材与创意 Idea！**  
> 我们会持续更新更多实时 3D 物理动态场景与 4K 工程/宇宙静态壁纸；也非常欢迎大家通过 [GitHub Issues](https://github.com/tonychen5577-tech/MotiWall/issues) 或发送邮件至 [`support@ansv.net`](mailto:support@ansv.net) 提供优质壁纸素材、物理仿真主题或创意 Idea！

- **统一桌面画布**：同时支持 MP4 / WebM 视频壁纸、4K 静态壁纸与多选图片定时轮播，无缝切换无需重启。

---

## 9 大可自定义工程师桌面组件

1. **双时区时钟与实时天气** — 支持本地与第二时区同步显示及城市实时天气。
2. **免管理员硬件遥测** — 无需 UAC 提权即可实时监测 CPU/GPU 温度与负载、内存、磁盘 I/O 及多网卡上传/下载网速。
3. **ANSV 仿真/编译守望与工程工具箱** — 自动守望 `MATLAB`、`Ansys Maxwell`、`Fluent`、`COMSOL`、`HFSS`、`MAPDL`、`Python` 与 `MSBuild` 进程状态，内置 **29 项电机/电磁工程单位换算** 与 **实时汇率**。
4. **本地持久化桌面便签与待办清单** — 配置与内容独立保存在本地，跨版本升级不丢失。
5. **系统音乐控制（SMTC）与 32 频段音频频谱** — 基于 WASAPI Loopback 的实时音频频谱律动。
6. **专注番茄钟** — 内置 `25m / 5m / 45m` 专注节奏。
7. **月历与里程碑倒数日** — 关键节点与项目交付倒计时一目了然。
8. **自定义快捷书签栏** — 支持高频网页/工具直达，带「编辑/完成」锁定开关防误删。
9. **多语言每日工程格言** — 配合右下角悬停按钮与「一键纯净看图」，随时隐藏全部组件专注壁纸本身。

<table>
  <tr>
    <td width="50%" align="center">
      <img src="docs/github-assets/showcase-converter.png" alt="29 项电磁工程单位换算" width="100%" /><br />
      <sub>29 项电机与电磁工程单位换算</sub>
    </td>
    <td width="50%" align="center">
      <img src="docs/github-assets/showcase-fx.png" alt="实时汇率与仿真守望" width="100%" /><br />
      <sub>实时汇率与求解器进程守望</sub>
    </td>
  </tr>
</table>

---

## 8 国语言免重启实时热切换

| 语言 | 代码 | 支持状态 |
| :--- | :--- | :--- |
| 简体中文 | `zh-CN` | 完整支持 |
| 繁體中文 | `zh-TW` | 完整支持 |
| English | `en` | 完整支持 |
| 日本語 | `ja` | 完整支持 |
| 한국어 | `ko` | 完整支持 |
| Deutsch | `de` | 完整支持 |
| Français | `fr` | 完整支持 |
| Español | `es` | 完整支持 |

---

## 版权与使用说明

© 2026–2027 **ANSV.NET** (Tony Chen). 保留所有权利。  
本软件以免费闭源形式发布，仅供个人与工程桌面使用；未经授权禁止二次打包商用或转售内置素材。
