# MotiWall — 面向工程师的桌面动态工作台

> **ANSV LAB // DESKTOP WORKBENCH**  
> 下载地址：[MotiWall v1.0.3 Windows 便携版](https://github.com/tonychen5577-tech/MotiWall/releases/tag/v1.0.3) ｜ 技术支持：`support@ansv.net`

---

## 1. 在 `ansv.net/simulations/` 顶部可放置的导流横幅文案

> 💡 **本地跑 Maxwell / Fluent / MATLAB 求解器耗时长？**  
> 试试免费开源的 **MotiWall（ANSV 桌面工作台）**——不用切窗口即可在桌面监控求解进程耗时、硬件负载与电机单位换算。[立即下载 v1.0.3 →](https://github.com/tonychen5577-tech/MotiWall/releases/tag/v1.0.3)

---

## 2. 技术知识库 / 公众号宣传正文模板

做电机仿真和机械设计时，经常遇到几个琐碎但高频的痛点：
- 跑 Maxwell / Fluent / COMSOL / MATLAB 时，每次都要切窗口看求解器还在不在跑、CPU/GPU 吃满了没有；
- 查磁钢、马达参数表时，频繁要在 `Gs ↔ mT`、`kOe ↔ kA/m`、`gf·cm ↔ mN·m`、`V/krpm ↔ N·m/A` 之间来回换算；
- 跨国联调项目要同时看两地时区和天气。

为此，我在开源动态壁纸引擎基础上定制并发布了 **MotiWall**，内置专属的 **ANSV LAB · 工作台** 模式：

![MotiWall 桌面全景实景](images/showcase-panorama.png)

1. **仿真 / 编译守望**：支持自定义监控进程关键词（默认包含 `matlab, fluent, maxwell, hfss, comsol, mapdl, python, msbuild`），桌面直接显示 `待命 / 运行中 / 已完成` 与耗时。
2. **29 组工程单位速查**：涵盖磁感应强度、矫顽力、微马达力矩、反电势/转矩常数、角度/弧分、气压、声学 dB 等双向换算，并可一键呼出 Windows 计算器。

![MotiWall 29组工程单位换算](images/showcase-converter.png)
3. **极低资源占用 + 全屏自动休眠**：打开 CAD、游戏或仿真软件全屏/窗口遮挡桌面时自动暂停动态壁纸，不抢占计算与显卡资源；支持一键关闭频谱进一步省电，多显示器可独立控制。
4. **多种动态壁纸玩法**：直接拖放视频、GIF、HTML/WebGL 网页或网页链接即可设为壁纸，支持 MPV 硬件解码与 3D 景深视差效果，以及任务栏透明/自适应配色。
5. **绿色便携免安装**：解压即可运行，支持开机自启动与 GitHub Releases 自动增量更新，并提供零依赖版与精简版双选择。

### 详细操作方法（4 步上手）

1. **解压启动（绿色免安装）**：
   - 受管控电脑下载 `MotiWall-v1.0.3-win-x64.zip`（252 MB），个人电脑可下载体积更小的 `MotiWall-v1.0.3-win-x64-lite.zip`（139 MB，如缺 `.NET 9` 首次启动会自动弹窗引导安装）；
   - 右键解压到固定文件夹后双击 `MotiWall.exe` 运行，右下角托盘图标右键可随时打开主界面、暂停/更换壁纸或检查在线更新。
2. **自定义桌面工作台卡片**：
   - 点击桌面右下角 **`⚙ 扩展设置`** 打开悬浮设置面板；
   - 点击 `时钟 / 硬件 / ANSV / 音乐 / 便签` 一键开关对应卡片；
   - 卡片右上角 **`📌`** 控制锁定/解锁（解锁后可自由拖拽位置，锁定后防误触），点 **`重置`** 恢复右上角默认排布；
   - 支持一键切换 `ANSV模式 / 通用模式`、`工业风 / 暗夜风` 与 `中文 / EN`。
3. **配置双时区、天气与壁纸轮换**：
   - 在设置面板中分别选择主/副时区，天气支持 `自动定位` 或中英文 `搜索城市`（如 `昆山`、`Munich`）；
   - 背景壁纸支持 `360 壁纸`（汽车机械、极简清新等分类）与 `Bing 每日壁纸`，可设置定时自动更换或点击 `换一张` 立即切换。
4. **仿真守望、工程换算与开机自启**：
   - 在 `仿真 / 编译守望` 输入框填写进程关键词（默认含 `matlab,fluent,maxwell,hfss,comsol,mapdl,python,msbuild`），软件运行期间自动计时，结束后提示总耗时；
   - 工程换算区支持 `Gs ↔ mT`、`gf·cm ↔ mN·m`、`V/krpm ↔ N·m/A` 等 29 组双向换算（点 `⇄` 对调，点 `🧮` 呼出系统计算器）；
   - 打开 MotiWall 主界面拖入本地 `MP4 / GIF / HTML` 或网址即可设为壁纸，并在 **设置 → 常规** 中开启 **开机自启动**。

### 快速上手演示

- **桌面工作台设置（扩展设置 / 天气 / 单位换算）**：
  ![工作台设置演示](images/desktop-hub-setup.gif)
- **壁纸库预览与拖放即用**：
  ![壁纸库预览与设置](images/main_preview.gif)
  ![拖放即用演示](images/main_dragdrop.gif)
- **高清视频与交互式网页壁纸**：
  ![视频壁纸演示](images/wallpaper_video.gif)
  ![网页壁纸演示](images/wallpaper_html.gif)
- **任务栏自适应、景深视差与屏保**：
  ![任务栏自适应](images/taskbar_theme.gif)
  ![景深视差壁纸](images/wallpaper_depth.gif)
  ![一键设作屏保](images/screen_saver.gif)

- **开源仓库**：https://github.com/tonychen5577-tech/MotiWall  
- **下载页面**：https://github.com/tonychen5577-tech/MotiWall/releases/tag/v1.0.3  
- **问题反馈**：https://github.com/tonychen5577-tech/MotiWall/issues 或邮件联系 `support@ansv.net`
