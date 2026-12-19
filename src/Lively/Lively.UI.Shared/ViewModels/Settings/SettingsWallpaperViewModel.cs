using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lively.Common;
using Lively.Common.Factories;
using Lively.Common.Helpers.Shell;
using Lively.Common.Helpers.Storage;
using Lively.Common.Services;
using Lively.Grpc.Client;
using Lively.Models;
using Lively.Models.Enums;
using Lively.UI.Shared.Factories;
using Lively.UI.Shared.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Lively.UI.Shared.ViewModels
{
    public partial class SettingsWallpaperViewModel : ObservableObject
    {
        private readonly IUserSettingsClient userSettings;
        private readonly IDesktopCoreClient desktopCore;
        private readonly IDialogService dialogService;
        private readonly IDispatcherService dispatcher;
        private readonly IDownloadService downloader;
        private readonly IResourceService i18n;
        private readonly IAudioDeviceFactory audioDeviceFactory;
        private readonly IApplicationsRulesFactory appRuleFactory;
        private readonly ICommandsClient commandsClient;
        private readonly IHttpClientFactory httpClientFactory;

        public SettingsWallpaperViewModel(IUserSettingsClient userSettings,
            IDesktopCoreClient desktopCore,
            IDialogService dialogService,
            IDispatcherService dispatcher,
            ICommandsClient commandsClient,
            IDownloadService downloader,
            IHttpClientFactory httpClientFactory,
            IResourceService i18n,
            IAudioDeviceFactory audioDeviceFactory,
            IApplicationsRulesFactory appRuleFactory)
        {
            this.i18n = i18n;
            this.userSettings = userSettings;
            this.desktopCore = desktopCore;
            this.dialogService = dialogService;
            this.appRuleFactory = appRuleFactory;
            this.commandsClient = commandsClient;
            this.httpClientFactory = httpClientFactory;
            this.audioDeviceFactory = audioDeviceFactory;
            this.dispatcher = dispatcher;
            this.downloader = downloader;

            AppMusicExclusionRules = new ObservableCollection<AppMusicExclusionRuleModel>(GetAppMusicExclusionRule());
            IsDesktopAutoWallpaper = userSettings.Settings.DesktopAutoWallpaper;
            //IsLockScreenAutoWallpaper = userSettings.Settings.LockScreenAutoWallpaper;
            SelectedWallpaperScalingIndex = (int)userSettings.Settings.WallpaperScaling;
            SelectedWallpaperInputMode = (int)userSettings.Settings.InputForward;
            MouseMoveOnDesktop = userSettings.Settings.MouseInputMovAlways;
            SelectedVideoPlayerIndex = (int)userSettings.Settings.VideoPlayer;
            VideoPlayerHWDecode = userSettings.Settings.VideoPlayerHwAccel;
            IsWindowsManageVideoColor = userSettings.Settings.VideoTargetColorSpaceMode == TargetColorspaceHintMode.source;
            SelectedGifPlayerIndex = (int)userSettings.Settings.GifPlayer;
            SelectedWebBrowserIndex = (int)userSettings.Settings.WebBrowser;
            WebDebuggingPort = userSettings.Settings.WebDebugPort;
            IsWebDebuggingEnabled = !string.IsNullOrEmpty(WebDebuggingPort);
            CefDiskCache = userSettings.Settings.CefDiskCache;
            // AudioDevices is populated only when IsShowAudioDevices is true for better UX.
        }

        private bool _isDesktopAutoWallpaper;
        public bool IsDesktopAutoWallpaper
        {
            get => _isDesktopAutoWallpaper;
            set
            {
                if (userSettings.Settings.DesktopAutoWallpaper != value)
                {
                    userSettings.Settings.DesktopAutoWallpaper = value;
                    UpdateSettingsConfigFile();
                }
                SetProperty(ref _isDesktopAutoWallpaper, value);
            }
        }

        //private bool _isLockScreenAutoWallpaper;
        //public bool IsLockScreenAutoWallpaper
        //{
        //    get => _isLockScreenAutoWallpaper;
        //    set
        //    {
        //        if (userSettings.Settings.LockScreenAutoWallpaper != value)
        //        {
        //            userSettings.Settings.LockScreenAutoWallpaper = value;
        //            UpdateSettingsConfigFile();
        //        }
        //        SetProperty(ref _isLockScreenAutoWallpaper, value);
        //    }
        //}

        private int _selectedWallpaperScalingIndex;
        public int SelectedWallpaperScalingIndex
        {
            get => _selectedWallpaperScalingIndex;
            set
            {
                if (userSettings.Settings.WallpaperScaling != (WallpaperScaler)value)
                {
                    userSettings.Settings.WallpaperScaling = (WallpaperScaler)value;
                    UpdateSettingsConfigFile();
                    _ = WallpaperRestart([WallpaperType.video, WallpaperType.picture, WallpaperType.videostream, WallpaperType.gif]);
                }
                SetProperty(ref _selectedWallpaperScalingIndex, value);
            }
        }

        private int _selectedWallpaperInputMode;
        public int SelectedWallpaperInputMode
        {
            get => _selectedWallpaperInputMode;
            set
            {
                if (userSettings.Settings.InputForward != (InputForwardMode)value)
                {
                    var newSetting = (InputForwardMode)value;
                    var previousSetting = userSettings.Settings.InputForward;
                    userSettings.Settings.InputForward = newSetting;
                    UpdateSettingsConfigFile();

                    if (newSetting == InputForwardMode.mousekeyboard)
                        DesktopUtil.SetDesktopIconVisibility(false);
                    else if (previousSetting == InputForwardMode.mousekeyboard)
                        DesktopUtil.SetDesktopIconVisibility(true);
                }
                IsDesktopIconsHidden = userSettings.Settings.InputForward == InputForwardMode.mousekeyboard;
                SetProperty(ref _selectedWallpaperInputMode, value);
            }
        }

        [ObservableProperty]
        private bool isDesktopIconsHidden;

        private bool _mouseMoveOnDesktop;
        public bool MouseMoveOnDesktop
        {
            get => _mouseMoveOnDesktop;
            set
            {
                if (userSettings.Settings.MouseInputMovAlways != value)
                {
                    userSettings.Settings.MouseInputMovAlways = value;
                    UpdateSettingsConfigFile();
                }
                SetProperty(ref _mouseMoveOnDesktop, value);
            }
        }

        [ObservableProperty]
        private bool isSelectedVideoPlayerAvailable;

        private int _selectedVideoPlayerIndex;
        public int SelectedVideoPlayerIndex
        {
            get => _selectedVideoPlayerIndex;
            set
            {
                IsSelectedVideoPlayerAvailable = IsVideoPlayerAvailable((LivelyMediaPlayer)value);

                if (userSettings.Settings.VideoPlayer != (LivelyMediaPlayer)value && IsSelectedVideoPlayerAvailable)
                {
                    userSettings.Settings.VideoPlayer = (LivelyMediaPlayer)value;
                    UpdateSettingsConfigFile();
                    _ = WallpaperRestart([WallpaperType.video, WallpaperType.picture, WallpaperType.videostream]);
                }
                SetProperty(ref _selectedVideoPlayerIndex, value);
            }
        }

        private bool _videoPlayerHWDecode;
        public bool VideoPlayerHWDecode
        {
            get => _videoPlayerHWDecode;
            set
            {
                if (userSettings.Settings.VideoPlayerHwAccel != value)
                {
                    userSettings.Settings.VideoPlayerHwAccel = value;
                    UpdateSettingsConfigFile();
                    //if mpv player is also set as gif player..
                    _ = WallpaperRestart([WallpaperType.video, WallpaperType.videostream, WallpaperType.gif]);
                }
                SetProperty(ref _videoPlayerHWDecode, value);
            }
        }

        private bool _isWindowsManageVideoColor;
        public bool IsWindowsManageVideoColor
        {
            get => _isWindowsManageVideoColor;
            set
            {
                var currentValue = value ? TargetColorspaceHintMode.source : TargetColorspaceHintMode.target;
                if (userSettings.Settings.VideoTargetColorSpaceMode != currentValue)
                {
                    userSettings.Settings.VideoTargetColorSpaceMode = currentValue;
                    UpdateSettingsConfigFile();
                    _ = WallpaperRestart([WallpaperType.video, WallpaperType.videostream, WallpaperType.gif]);
                }
                SetProperty(ref _isWindowsManageVideoColor, value);
            }
        }

        [ObservableProperty]
        private bool isSelectedGifPlayerAvailable;

        private int _selectedGifPlayerIndex;
        public int SelectedGifPlayerIndex
        {
            get => _selectedGifPlayerIndex;
            set
            {
                IsSelectedGifPlayerAvailable = IsGifPlayerAvailable((LivelyGifPlayer)value);
                if (userSettings.Settings.GifPlayer != (LivelyGifPlayer)value && IsSelectedGifPlayerAvailable)
                {
                    userSettings.Settings.GifPlayer = (LivelyGifPlayer)value;
                    UpdateSettingsConfigFile();
                    _ = WallpaperRestart([WallpaperType.gif, WallpaperType.picture]);
                }
                SetProperty(ref _selectedGifPlayerIndex, value);
            }
        }

        [ObservableProperty]
        private bool isSelectedWebBrowserAvailable;

        private int _selectedWebBrowserIndex;
        public int SelectedWebBrowserIndex
        {
            get => _selectedWebBrowserIndex;
            set
            {
                IsSelectedWebBrowserAvailable = IsWebPlayerAvailable((LivelyWebBrowser)value);
                IsWebView2Required = !WebViewUtil.IsWebView2Available() && IsSelectedWebBrowserAvailable && ((LivelyWebBrowser)value) == LivelyWebBrowser.webview2;
                if (userSettings.Settings.WebBrowser != (LivelyWebBrowser)value && IsSelectedWebBrowserAvailable)
                {
                    userSettings.Settings.WebBrowser = (LivelyWebBrowser)value;
                    UpdateSettingsConfigFile();
                    _ = WallpaperRestart([WallpaperType.web, WallpaperType.webaudio, WallpaperType.url, WallpaperType.videostream]);
                }
                SetProperty(ref _selectedWebBrowserIndex, value);
            }
        }

        [ObservableProperty]
        private bool isWebView2Required;

        [ObservableProperty]
        private bool isWebView2Installing;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsPluginIdle))]
        private bool isPluginInstalling;

        public bool IsPluginIdle => !IsPluginInstalling;

        private static bool IsZh => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
        private static string L(string zh, string en) => IsZh ? zh : en;

        [ObservableProperty]
        private string pluginInstallButtonText = IsZh ? "一键下载安装" : "Download & Install";

        [RelayCommand]
        private async Task InstallVideoPlugin()
        {
            var selected = (LivelyMediaPlayer)SelectedVideoPlayerIndex;
            var (assetPrefix, folderName) = selected switch
            {
                LivelyMediaPlayer.mpv => ("lively_player_mpv", "mpv"),
                LivelyMediaPlayer.libvlcExt => ("lively_player_libvlc", "libvlc"),
                _ => (null, null)
            };

            if (assetPrefix == null)
            {
                await dialogService.ShowDialogAsync(L("当前所选播放器暂无在线自动安装包。", "No online auto-installer package is available for the selected player."), L("提示", "Notice"), L("确定", "OK"));
                return;
            }

            if (await InstallPluginPackageAsync(assetPrefix, folderName))
            {
                IsSelectedVideoPlayerAvailable = IsVideoPlayerAvailable(selected);
                if (IsSelectedVideoPlayerAvailable && userSettings.Settings.VideoPlayer != selected)
                {
                    userSettings.Settings.VideoPlayer = selected;
                    UpdateSettingsConfigFile();
                    _ = WallpaperRestart([WallpaperType.video]);
                }
            }
        }

        [RelayCommand]
        private async Task InstallGifPlugin()
        {
            var selected = (LivelyGifPlayer)SelectedGifPlayerIndex;
            var (assetPrefix, folderName) = selected switch
            {
                LivelyGifPlayer.mpv => ("lively_player_mpv", "mpv"),
                LivelyGifPlayer.libvlcExt => ("lively_player_libvlc", "libvlc"),
                _ => (null, null)
            };

            if (assetPrefix == null)
            {
                await dialogService.ShowDialogAsync(L("当前所选播放器暂无在线自动安装包。", "No online auto-installer package is available for the selected player."), L("提示", "Notice"), L("确定", "OK"));
                return;
            }

            if (await InstallPluginPackageAsync(assetPrefix, folderName))
            {
                IsSelectedGifPlayerAvailable = IsGifPlayerAvailable(selected);
                if (IsSelectedGifPlayerAvailable && userSettings.Settings.GifPlayer != selected)
                {
                    userSettings.Settings.GifPlayer = selected;
                    UpdateSettingsConfigFile();
                    _ = WallpaperRestart([WallpaperType.gif, WallpaperType.picture]);
                }
            }
        }

        private async Task<bool> InstallPluginPackageAsync(string assetPrefix, string targetSubDir)
        {
            if (IsPluginInstalling)
                return false;

            Directory.CreateDirectory(Constants.CommonPaths.TempDir);
            var tempZip = Path.Combine(Constants.CommonPaths.TempDir, $"{assetPrefix}_{Guid.NewGuid():N}.zip");

            try
            {
                IsPluginInstalling = true;
                PluginInstallButtonText = L("正在查询版本...", "Checking release...");

                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromMinutes(5);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("MotiWall/1.0");

                var downloadUrl = await FindPluginAssetUrlAsync(client, assetPrefix, targetSubDir);
                if (string.IsNullOrWhiteSpace(downloadUrl))
                {
                    await dialogService.ShowDialogAsync(
                        L($"未在发布源中找到 {assetPrefix}，请稍后重试或手动将插件解压到 plugins\\{targetSubDir} 目录。",
                          $"Could not find {assetPrefix} in release sources. Please try again later or extract it manually to plugins\\{targetSubDir}."),
                        L("下载失败", "Download Failed"),
                        L("确定", "OK"));
                    return false;
                }

                var isSevenZip = downloadUrl.EndsWith(".7z", StringComparison.OrdinalIgnoreCase);
                if (isSevenZip)
                    tempZip = Path.ChangeExtension(tempZip, ".7z");

                PluginInstallButtonText = L("下载中 0%", "Downloading 0%");
                using (var resp = await client.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead))
                {
                    resp.EnsureSuccessStatusCode();
                    var total = resp.Content.Headers.ContentLength ?? -1L;
                    await using var src = await resp.Content.ReadAsStreamAsync();
                    await using var dst = new FileStream(tempZip, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                    var buffer = new byte[81920];
                    long readTotal = 0;
                    int read;
                    while ((read = await src.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        await dst.WriteAsync(buffer, 0, read);
                        readTotal += read;
                        if (total > 0)
                        {
                            var pct = (int)(readTotal * 100 / total);
                            PluginInstallButtonText = L($"下载中 {pct}%", $"Downloading {pct}%");
                        }
                        else
                        {
                            PluginInstallButtonText = L($"下载中 {readTotal / (1024 * 1024.0):0.0} MB", $"Downloading {readTotal / (1024 * 1024.0):0.0} MB");
                        }
                    }
                }

                PluginInstallButtonText = L("正在解压安装...", "Extracting & installing...");
                var pluginsRoot = Path.Combine(desktopCore.BaseDirectory, "plugins");
                await Task.Run(() =>
                {
                    if (isSevenZip)
                        ExtractSevenZip(tempZip, Path.Combine(pluginsRoot, targetSubDir));
                    else
                        ExtractPluginZip(tempZip, pluginsRoot, targetSubDir);
                });
                return true;
            }
            catch (Exception ex)
            {
                await dialogService.ShowDialogAsync(L($"安装插件失败：{ex.Message}", $"Plugin installation failed: {ex.Message}"), L("错误", "Error"), L("确定", "OK"));
                return false;
            }
            finally
            {
                IsPluginInstalling = false;
                PluginInstallButtonText = L("一键下载安装", "Download & Install");
                if (File.Exists(tempZip))
                {
                    try { File.Delete(tempZip); } catch { }
                }
            }
        }

        private static async Task<string> FindPluginAssetUrlAsync(HttpClient client, string assetPrefix, string targetSubDir)
        {
            string[] releaseApis =
            [
                "https://api.github.com/repos/tonychen5577-tech/MotiWall/releases?per_page=20",
                "https://api.github.com/repos/rocksdanister/lively-beta/releases?per_page=20",
                "https://api.github.com/repos/rocksdanister/lively/releases?per_page=20"
            ];

            foreach (var api in releaseApis)
            {
                try
                {
                    using var resp = await client.GetAsync(api);
                    if (!resp.IsSuccessStatusCode)
                        continue;

                    await using var stream = await resp.Content.ReadAsStreamAsync();
                    using var doc = await JsonDocument.ParseAsync(stream);
                    if (doc.RootElement.ValueKind != JsonValueKind.Array)
                        continue;

                    foreach (var release in doc.RootElement.EnumerateArray())
                    {
                        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                            continue;

                        foreach (var asset in assets.EnumerateArray())
                        {
                            if (!asset.TryGetProperty("name", out var nameProp) || !asset.TryGetProperty("browser_download_url", out var urlProp))
                                continue;

                            var name = nameProp.GetString() ?? string.Empty;
                            if (name.StartsWith(assetPrefix, StringComparison.OrdinalIgnoreCase) &&
                                name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                            {
                                return urlProp.GetString();
                            }
                        }
                    }
                }
                catch
                {
                    // Try next release source.
                }
            }

            if (targetSubDir == "mpv")
            {
                string[] mpvApis =
                [
                    "https://api.github.com/repos/zhongfly/mpv-winbuild/releases?per_page=3",
                    "https://api.github.com/repos/shinchiro/mpv-winbuild-cmake/releases?per_page=3"
                ];
                foreach (var api in mpvApis)
                {
                    try
                    {
                        using var resp = await client.GetAsync(api);
                        if (!resp.IsSuccessStatusCode)
                            continue;

                        await using var stream = await resp.Content.ReadAsStreamAsync();
                        using var doc = await JsonDocument.ParseAsync(stream);
                        if (doc.RootElement.ValueKind != JsonValueKind.Array)
                            continue;

                        foreach (var release in doc.RootElement.EnumerateArray())
                        {
                            if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                                continue;

                            foreach (var asset in assets.EnumerateArray())
                            {
                                if (!asset.TryGetProperty("name", out var nameProp) || !asset.TryGetProperty("browser_download_url", out var urlProp))
                                    continue;

                                var name = nameProp.GetString() ?? string.Empty;
                                if (name.StartsWith("mpv-x86_64-2", StringComparison.OrdinalIgnoreCase) &&
                                    name.EndsWith(".7z", StringComparison.OrdinalIgnoreCase) &&
                                    !name.Contains("dev", StringComparison.OrdinalIgnoreCase))
                                {
                                    return urlProp.GetString();
                                }
                            }
                        }
                    }
                    catch
                    {
                        // Try next mpv source.
                    }
                }
            }

            return null;
        }

        private static void ExtractSevenZip(string archivePath, string targetDir)
        {
            Directory.CreateDirectory(targetDir);
            var psi = new ProcessStartInfo
            {
                FileName = "tar.exe",
                Arguments = $"-xf \"{archivePath}\" -C \"{targetDir}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };
            using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start tar.exe");
            var err = proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            if (proc.ExitCode != 0)
                throw new InvalidOperationException(L($"解压失败 (tar exit {proc.ExitCode}): {err}", $"Extraction failed (tar exit {proc.ExitCode}): {err}"));
        }

        private static void ExtractPluginZip(string zipPath, string pluginsRoot, string targetSubDir)
        {
            Directory.CreateDirectory(pluginsRoot);
            using var archive = ZipFile.OpenRead(zipPath);
            var hasSubDirPrefix = archive.Entries.Any(e =>
                e.FullName.StartsWith(targetSubDir + "/", StringComparison.OrdinalIgnoreCase) ||
                e.FullName.StartsWith(targetSubDir + "\\", StringComparison.OrdinalIgnoreCase) ||
                e.FullName.StartsWith("plugins/", StringComparison.OrdinalIgnoreCase) ||
                e.FullName.StartsWith("plugins\\", StringComparison.OrdinalIgnoreCase));

            var extractRoot = hasSubDirPrefix
                ? (archive.Entries.Any(e => e.FullName.StartsWith("plugins/", StringComparison.OrdinalIgnoreCase) || e.FullName.StartsWith("plugins\\", StringComparison.OrdinalIgnoreCase))
                    ? Directory.GetParent(pluginsRoot)!.FullName
                    : pluginsRoot)
                : Path.Combine(pluginsRoot, targetSubDir);

            Directory.CreateDirectory(extractRoot);
            ZipFile.ExtractToDirectory(zipPath, extractRoot, overwriteFiles: true);
        }

        [RelayCommand]
        private async Task InstallWebView2()
        {
            try
            {
                IsWebView2Installing = true;

                if (await WebViewUtil.InstallWebView2(downloader))
                {
                    // Restart wallpaper
                    _ = WallpaperRestart([WallpaperType.web, WallpaperType.webaudio, WallpaperType.url, WallpaperType.videostream]);
                    // Restart to reload WebView2 (Update changelog page.)
                    _ = commandsClient.RestartUI();
                }
                else
                {
                    LinkUtil.OpenBrowser(WebViewUtil.DownloadUrl);
                }
            }
            finally
            {
                IsWebView2Installing = false;
            }
        }

        private bool _isWebDebuggingEnabled;
        public bool IsWebDebuggingEnabled
        {
            get => _isWebDebuggingEnabled;
            set
            {
                if (SetProperty(ref _isWebDebuggingEnabled, value))
                {
                    if (value && string.IsNullOrWhiteSpace(WebDebuggingPort))
                        WebDebuggingPort = "9223";
                    else if (!value)
                        WebDebuggingPort = string.Empty;
                }
            }
        }

        private string _webDebuggingPort;
        public string WebDebuggingPort
        {
            get => _webDebuggingPort;
            set
            {
                if (userSettings.Settings.WebDebugPort != value)
                {
                    userSettings.Settings.WebDebugPort = value;
                    UpdateSettingsConfigFile();
                }
                SetProperty(ref _webDebuggingPort, value);
            }
        }

        private bool _cefDiskCache;
        public bool CefDiskCache
        {
            get => _cefDiskCache;
            set
            {
                if (userSettings.Settings.CefDiskCache != value)
                {
                    userSettings.Settings.CefDiskCache = value;
                    UpdateSettingsConfigFile();
                }
                SetProperty(ref _cefDiskCache, value);
            }
        }

        #region apprules

        [ObservableProperty]
        private bool isMusicSettingsChanged;

        private bool _isShowAudioDevices;
        public bool IsShowAudioDevices
        {
            get => _isShowAudioDevices;
            set
            {
                if (value && AudioDevices == null)
                {
                    var defaultName = i18n.GetString("TextDefault/Text");
                    var defaultIcon = "ms-appx:///Assets/icons8-audio-96.png";
                    try
                    {
                        AudioDevices = new ObservableCollection<AudioDevice>(audioDeviceFactory.GetRenderDevices());
                        var defaultDevice = audioDeviceFactory.GetDefaultRenderDevice();
                        defaultName = $"{defaultName} [{defaultDevice.Name}]";
                        defaultIcon = defaultDevice.DeviceIcon;
                    }
                    catch {
                        AudioDevices = [];
                    }
                    AudioDevices.Insert(0, new(string.Empty, defaultName, defaultIcon));
                    SelectedAudioDevice = AudioDevices.FirstOrDefault(x => x.Id == userSettings.Settings.VisualizerAudioDeviceId) ?? AudioDevices[0];
                }
                SetProperty(ref _isShowAudioDevices, value);
            }
        }

        [ObservableProperty]
        private ObservableCollection<AudioDevice> audioDevices;

        private AudioDevice _selectedAudioDevice;
        public AudioDevice SelectedAudioDevice
        {
            get => _selectedAudioDevice;
            set
            {
                if (value != null && userSettings.Settings.VisualizerAudioDeviceId != value.Id)
                {
                    userSettings.Settings.VisualizerAudioDeviceId = value.Id;
                    UpdateSettingsConfigFile();

                    IsMusicSettingsChanged = true;
                }
                SetProperty(ref _selectedAudioDevice, value);
            }
        }

        [ObservableProperty]
        private ObservableCollection<AppMusicExclusionRuleModel> appMusicExclusionRules;

        private AppMusicExclusionRuleModel _selectedAppMusicExclusionRuleItem;
        public AppMusicExclusionRuleModel SelectedAppMusicExclusionRuleItem
        {
            get => _selectedAppMusicExclusionRuleItem;
            set
            {
                SetProperty(ref _selectedAppMusicExclusionRuleItem, value);
                RemoveAppMusicExclusionRuleCommand.NotifyCanExecuteChanged();
            }
        }

        [RelayCommand]
        private async Task AddAppMusicExclusionRule()
        {
            var result = await dialogService.ShowApplicationPickerDialogAsync();
            if (result is null)
                return;

            try
            {
                var rule = appRuleFactory.CreateAppMusicExclusionRule(result.AppPath);
                if (AppMusicExclusionRules.Any(x => x.AppName.Equals(rule.AppName, StringComparison.Ordinal)))
                    return;

                AppMusicExclusionRules.Add(rule);
                IsMusicSettingsChanged = true;
                UpdateAppMusicExclusionRule();
            }
            catch { /* Failed to parse program information, ignore. */ }
        }

        [RelayCommand(CanExecute = nameof(CanRemoveAppRule))]
        private void RemoveAppMusicExclusionRule()
        {
            AppMusicExclusionRules.Remove(SelectedAppMusicExclusionRuleItem);
            IsMusicSettingsChanged = true;
            UpdateAppMusicExclusionRule();
        }

        private bool CanRemoveAppRule => SelectedAppMusicExclusionRuleItem != null;

        [RelayCommand]
        private async Task RestartMusicWallpapers()
        {
            IsMusicSettingsChanged = false;
            await WallpaperRestart([WallpaperType.web, WallpaperType.webaudio]);
        }

        private void UpdateAppMusicExclusionRule()
        {
            JsonStorage<List<AppMusicExclusionRuleModel>>.StoreData(Constants.CommonPaths.MusicAppExclusionRulesPath, AppMusicExclusionRules.ToList());
        }

        private static List<AppMusicExclusionRuleModel> GetAppMusicExclusionRule()
        {
            try
            {
                if (File.Exists(Constants.CommonPaths.MusicAppExclusionRulesPath))
                    return JsonStorage<List<AppMusicExclusionRuleModel>>.LoadData(Constants.CommonPaths.MusicAppExclusionRulesPath);
            }
            catch { /* Ignore */ }
            return [];
        }

        #endregion //apprules

        public void UpdateSettingsConfigFile()
        {
            _ = dispatcher.TryEnqueue(userSettings.Save<SettingsModel>);
        }

        private bool IsVideoPlayerAvailable(LivelyMediaPlayer mp)
        {
            return mp switch
            {
                LivelyMediaPlayer.libvlc => false, //depreciated
                LivelyMediaPlayer.libmpv => false, //depreciated
                LivelyMediaPlayer.wmf => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.WmfPath)),
                LivelyMediaPlayer.libvlcExt => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.LibVlcPath)),
                LivelyMediaPlayer.libmpvExt => false, //depreciated
                LivelyMediaPlayer.mpv => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.MpvPath)),
                LivelyMediaPlayer.vlc => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.VlcPath)),
                _ => false,
            };
        }

        private bool IsGifPlayerAvailable(LivelyGifPlayer gp)
        {
            return gp switch
            {
                LivelyGifPlayer.win10Img => false, //xaml island
                LivelyGifPlayer.libmpvExt => false,
                LivelyGifPlayer.mpv => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.MpvPath)),
                LivelyGifPlayer.libvlcExt => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.LibVlcPath)),
                _ => false,
            };
        }

        private bool IsWebPlayerAvailable(LivelyWebBrowser wp)
        {
            return wp switch
            {
                LivelyWebBrowser.cef => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.CefSharpPath)),
                LivelyWebBrowser.webview2 => File.Exists(Path.Combine(desktopCore.BaseDirectory, Constants.PlayerPartialPaths.WebView2Path)),
                _ => false,
            };
        }

        private async Task WallpaperRestart(WallpaperType[] type)
        {
            var originalWallpapers = desktopCore.Wallpapers.Where(x => type.Any(y => y == x.Category)).ToList();
            if (originalWallpapers.Any())
            {
                foreach (var item in type)
                {
                    await desktopCore.CloseWallpaper(item);
                }

                foreach (var item in originalWallpapers)
                {
                    await desktopCore.SetWallpaper(item.LivelyInfoFolderPath, item.Display.DeviceId);
                    if (userSettings.Settings.WallpaperArrangement == WallpaperArrangement.span
                        || userSettings.Settings.WallpaperArrangement == WallpaperArrangement.duplicate)
                    {
                        break;
                    }
                }
            }
        }
    }
}
