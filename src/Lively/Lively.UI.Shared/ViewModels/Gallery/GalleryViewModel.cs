using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.WinUI.Collections;
using Lively.Common;
using Lively.Common.Services;
using Lively.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Lively.UI.Shared.ViewModels
{
    public partial class GalleryViewModel : ObservableObject, IIncrementalSource<GalleryModel>
    {
        private const string AnsvCuratedIndexUrl = "https://motiwalls.com/wallpapers/index.json";
        private const string WallhavenSearchUrl = "https://wallhaven.cc/api/v1/search?purity=100&sorting=toplist";
        private const string BingArchivePath = "/HPImageArchive.aspx?format=js&idx=0&n=8&mkt=zh-CN";
        private const string BingBaseUrl = "https://www.bing.com";
        private const string BingCnBaseUrl = "https://cn.bing.com";

        [ObservableProperty]
        private IncrementalLoadingCollection<GalleryViewModel, GalleryModel> wallpapers;

        [ObservableProperty]
        private int selectedCategoryIndex = 0;

        [ObservableProperty]
        private string searchQuery = string.Empty;

        [ObservableProperty]
        private bool isLoading;

        private readonly ConcurrentDictionary<string, CancellationTokenSource> activeDownloads = new();
        private readonly IHttpClientFactory httpClientFactory;
        private readonly IDialogService dialogService;
        private readonly LibraryViewModel libraryVm;
        private readonly IDispatcherService dispatcher;
        private readonly ICacheService cacheService;
        private readonly IResourceService i18n;

        public GalleryViewModel(IHttpClientFactory httpClientFactory,
            LibraryViewModel libraryVm,
            IDialogService dialogService,
            IDispatcherService dispatcher,
            ICacheService cacheService,
            IResourceService i18n)
        {
            this.httpClientFactory = httpClientFactory;
            this.libraryVm = libraryVm;
            this.dialogService = dialogService;
            this.cacheService = cacheService;
            this.dispatcher = dispatcher;
            this.i18n = i18n;

            UpdateLocalizedLabels();
            i18n.CultureChanged += (_, lang) =>
            {
                currentLangOverride = lang;
                dispatcher.TryEnqueue(UpdateLocalizedLabels);
            };

            Wallpapers = new IncrementalLoadingCollection<GalleryViewModel, GalleryModel>(this);

            libraryVm.WallpaperDeleted += (s, id) =>
            {
                var item = Wallpapers?.FirstOrDefault(x => x.LivelyInfo.Id == id);
                if (item != null)
                {
                    item.IsInstalled = false;
                }
            };
        }

        private string currentLangOverride;
        private bool isUpdatingCategories;

        private bool IsZh
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(currentLangOverride))
                    return currentLangOverride.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
                var title = i18n?.GetString("TitleGallery");
                if (!string.IsNullOrWhiteSpace(title) && title.Contains("图库"))
                    return true;
                return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
            }
        }

        public sealed class GalleryCategoryItem
        {
            private readonly Func<bool> isZhProvider;

            public GalleryCategoryItem(string key, string zhLabel, string enLabel, Func<bool> isZhProvider = null)
            {
                Key = key;
                ZhLabel = zhLabel;
                EnLabel = enLabel;
                this.isZhProvider = isZhProvider;
            }

            public string Key { get; }
            public string ZhLabel { get; set; }
            public string EnLabel { get; set; }
            public string Label => (isZhProvider?.Invoke() ?? false) ? ZhLabel : EnLabel;
            public override string ToString() => Label;
        }

        public ObservableCollection<GalleryCategoryItem> Categories { get; } = new();

        private void EnsureDefaultCategories()
        {
            if (Categories.Count > 0)
                return;

            Func<bool> zh = () => IsZh;
            var defaults = new[]
            {
                new GalleryCategoryItem("ansv:all", "ANSV 精选 · 全部 4K", "ANSV Curated · All 4K", zh),
                new GalleryCategoryItem("ansv:cosmos", "ANSV 精选 · 宇宙与空间站", "ANSV Curated · Space & ISS", zh),
                new GalleryCategoryItem("wallhaven", "Wallhaven 热门", "Wallhaven Top", zh),
                new GalleryCategoryItem("bing", "必应精选", "Bing Featured", zh),
                new GalleryCategoryItem("360:36", "360 壁纸 · 4K 精选", "360 · 4K Ultra", zh),
                new GalleryCategoryItem("360:9", "360 壁纸 · 风景大片", "360 · Scenery", zh),
                new GalleryCategoryItem("360:26", "360 壁纸 · 动漫二次元", "360 · Anime", zh),
                new GalleryCategoryItem("360:5", "360 壁纸 · 游戏世界", "360 · Gaming", zh),
                new GalleryCategoryItem("360:15", "360 壁纸 · 极简清新", "360 · Minimal & Fresh", zh),
                new GalleryCategoryItem("360:12", "360 壁纸 · 汽车机械", "360 · Cars & Tech", zh),
            };
            foreach (var item in defaults)
                Categories.Add(item);
        }

        private string searchPlaceholderText = "Search wallpapers...";

        [ObservableProperty]
        private string refreshTooltip = "Refresh";

        public string SearchPlaceholderText
        {
            get => searchPlaceholderText;
            set => SetProperty(ref searchPlaceholderText, value);
        }

        private void UpdateLocalizedLabels()
        {
            EnsureDefaultCategories();
            SearchPlaceholderText = IsZh ? "搜索壁纸关键词..." : "Search wallpapers...";
            RefreshTooltip = IsZh ? "刷新" : "Refresh";
            // Refresh ComboBox item display text on culture change without triggering refresh loop
            isUpdatingCategories = true;
            try
            {
                var idx = SelectedCategoryIndex;
                Func<bool> zh = () => IsZh;
                for (int i = 0; i < Categories.Count; i++)
                    Categories[i] = new GalleryCategoryItem(Categories[i].Key, Categories[i].ZhLabel, Categories[i].EnLabel, zh);
                SelectedCategoryIndex = Math.Clamp(idx, 0, Math.Max(0, Categories.Count - 1));
            }
            finally
            {
                isUpdatingCategories = false;
            }
        }

        partial void OnSelectedCategoryIndexChanged(int value)
        {
            if (isUpdatingCategories || value < 0)
                return;
            _ = RefreshWallpapersAsync();
        }

        [RelayCommand]
        private async Task Search()
        {
            await RefreshWallpapersAsync();
        }

        [RelayCommand]
        private async Task Refresh()
        {
            await RefreshWallpapersAsync();
        }

        private async Task RefreshWallpapersAsync()
        {
            if (Wallpapers == null)
                return;

            await Wallpapers.RefreshAsync();
        }

        public async Task<IEnumerable<GalleryModel>> GetPagedItemsAsync(int pageIndex, int pageSize, CancellationToken cancellationToken = default)
        {
            try
            {
                SetLoading(true);
                var key = (SelectedCategoryIndex >= 0 && SelectedCategoryIndex < Categories.Count)
                    ? Categories[SelectedCategoryIndex].Key
                    : "ansv:all";

                if (key.StartsWith("ansv:", StringComparison.Ordinal))
                {
                    try
                    {
                        var ansvItems = await FetchAnsvWallpapersAsync(key.Substring(5), pageIndex, cancellationToken);
                        if (ansvItems.Count > 0 || pageIndex > 0)
                            return ansvItems;
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        return Array.Empty<GalleryModel>();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"ANSV fetch failed, falling back to Bing: {ex.Message}");
                    }
                    return await FetchBingWallpapersAsync(pageIndex, cancellationToken);
                }
                if (key == "bing")
                    return await FetchBingWallpapersAsync(pageIndex, cancellationToken);
                if (key.StartsWith("360:", StringComparison.Ordinal))
                    return await Fetch360WallpapersAsync(key.Substring(4), pageIndex, cancellationToken);

                try
                {
                    return await FetchWallhavenWallpapersAsync(pageIndex, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return Array.Empty<GalleryModel>();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Wallhaven fetch failed, falling back to 360/Bing: {ex.Message}");
                    try
                    {
                        return await Fetch360WallpapersAsync("36", pageIndex, cancellationToken);
                    }
                    catch
                    {
                        return await FetchBingWallpapersAsync(pageIndex, cancellationToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return Array.Empty<GalleryModel>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Gallery fetch failed: {ex}");
                return Array.Empty<GalleryModel>();
            }
            finally
            {
                SetLoading(false);
            }
        }

        private void SetLoading(bool value)
        {
            dispatcher.TryEnqueue(() => IsLoading = value);
        }

        private async Task<List<GalleryModel>> FetchAnsvWallpapersAsync(string categoryId, int pageIndex, CancellationToken cancellationToken)
        {
            if (pageIndex > 0)
                return new List<GalleryModel>();

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(25);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MotiWall/1.0 (+https://motiwalls.com)");
            using var response = await client.GetAsync(AnsvCuratedIndexUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            // Dynamically merge any new categories published on motiwalls.com/wallpapers/index.json
            if (doc.RootElement.TryGetProperty("categories", out var catsProp) && catsProp.ValueKind == JsonValueKind.Array)
            {
                var remoteCats = new List<GalleryCategoryItem>();
                foreach (var c in catsProp.EnumerateArray())
                {
                    var cid = GetStringProperty(c, "id");
                    var zh = GetStringProperty(c, "zh");
                    var en = GetStringProperty(c, "en");
                    if (!string.IsNullOrWhiteSpace(cid))
                        remoteCats.Add(new GalleryCategoryItem($"ansv:{cid}", zh ?? cid, en ?? cid, () => IsZh));
                }
                if (remoteCats.Count > 0)
                {
                    dispatcher.TryEnqueue(() =>
                    {
                        var existingAnsv = Categories.Where(x => x.Key.StartsWith("ansv:", StringComparison.Ordinal)).ToList();
                        bool same = existingAnsv.Count == remoteCats.Count &&
                            existingAnsv.Zip(remoteCats, (a, b) => a.Key == b.Key && a.ZhLabel == b.ZhLabel && a.EnLabel == b.EnLabel).All(x => x);
                        if (same)
                            return;

                        isUpdatingCategories = true;
                        try
                        {
                            var currentKey = (SelectedCategoryIndex >= 0 && SelectedCategoryIndex < Categories.Count)
                                ? Categories[SelectedCategoryIndex].Key
                                : "ansv:all";
                            for (int i = Categories.Count - 1; i >= 0; i--)
                            {
                                if (Categories[i].Key.StartsWith("ansv:", StringComparison.Ordinal))
                                    Categories.RemoveAt(i);
                            }
                            for (int i = 0; i < remoteCats.Count; i++)
                                Categories.Insert(i, remoteCats[i]);
                            var newIdx = Categories.ToList().FindIndex(x => x.Key == currentKey);
                            SelectedCategoryIndex = newIdx >= 0 ? newIdx : 0;
                        }
                        finally
                        {
                            isUpdatingCategories = false;
                        }
                    });
                }
            }

            var items = new List<GalleryModel>();
            if (!doc.RootElement.TryGetProperty("items", out var itemsProp) || itemsProp.ValueKind != JsonValueKind.Array)
                return items;

            var kw = SearchQuery?.Trim();
            foreach (var entry in itemsProp.EnumerateArray())
            {
                var itemCat = GetStringProperty(entry, "category") ?? "cosmos";
                if (!string.Equals(categoryId, "all", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(itemCat, categoryId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var id = GetStringProperty(entry, "id");
                var title = GetStringProperty(entry, "title") ?? id;
                var sourceUrl = GetStringProperty(entry, "url");
                var resolution = GetStringProperty(entry, "resolution") ?? "3840x2160";
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(sourceUrl))
                    continue;

                if (!string.IsNullOrWhiteSpace(kw) &&
                    (title?.IndexOf(kw, StringComparison.OrdinalIgnoreCase) ?? -1) < 0 &&
                    itemCat.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var info = new LivelyInfoModel
                {
                    Id = $"ansv_{id}",
                    Title = title,
                    Desc = $"NASA 4K · {resolution}",
                    Thumbnail = sourceUrl,
                    Preview = sourceUrl
                };

                var isInstalled = libraryVm.LibraryItems.Any(x =>
                    string.Equals(x.LivelyInfo.Id, info.Id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase));

                var model = new GalleryModel(info, isInstalled)
                {
                    SourceUrl = sourceUrl,
                    SourceFileName = GetFileNameFromUrl(sourceUrl, $"ansv_{id}.jpg")
                };
                _ = SetCacheImageAsync(model, sourceUrl);
                items.Add(model);
            }

            return items;
        }

        private async Task<List<GalleryModel>> FetchWallhavenWallpapersAsync(int pageIndex, CancellationToken cancellationToken)
        {
            var url = $"{WallhavenSearchUrl}&page={pageIndex + 1}";
            if (!string.IsNullOrWhiteSpace(SearchQuery))
                url += $"&q={Uri.EscapeDataString(SearchQuery.Trim())}";

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MotiWall/1.0 (+https://github.com/tonychen5577-tech/MotiWall)");
            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var items = new List<GalleryModel>();
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return items;

            foreach (var entry in data.EnumerateArray())
            {
                var id = GetStringProperty(entry, "id");
                var sourceUrl = GetStringProperty(entry, "path");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(sourceUrl))
                    continue;

                string thumbUrl = null;
                if (entry.TryGetProperty("thumbs", out var thumbs) && thumbs.ValueKind == JsonValueKind.Object)
                {
                    thumbUrl = GetStringProperty(thumbs, "large")
                               ?? GetStringProperty(thumbs, "original")
                               ?? GetStringProperty(thumbs, "small");
                }
                thumbUrl ??= sourceUrl;

                var resolution = GetStringProperty(entry, "resolution") ?? string.Empty;
                var category = GetStringProperty(entry, "category") ?? "wallpaper";
                var title = $"Wallhaven #{id}";
                var desc = string.IsNullOrEmpty(resolution) ? category : $"{resolution} · {category}";

                var info = new LivelyInfoModel
                {
                    Id = $"wallhaven_{id}",
                    Title = title,
                    Desc = desc,
                    Thumbnail = thumbUrl,
                    Preview = thumbUrl
                };

                var isInstalled = libraryVm.LibraryItems.Any(x =>
                    string.Equals(x.LivelyInfo.Id, info.Id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase));

                var model = new GalleryModel(info, isInstalled)
                {
                    SourceUrl = sourceUrl,
                    SourceFileName = GetFileNameFromUrl(sourceUrl, $"wallhaven_{id}.jpg")
                };
                _ = SetCacheImageAsync(model, thumbUrl);
                items.Add(model);
            }

            return items;
        }

        private async Task<List<GalleryModel>> Fetch360WallpapersAsync(string cid, int pageIndex, CancellationToken cancellationToken)
        {
            const int count = 24;
            var start = pageIndex * count;
            var kw = SearchQuery?.Trim();
            var url = string.IsNullOrWhiteSpace(kw)
                ? $"http://wallpaper.apc.360.cn/index.php?c=WallPaper&a=getAppsByCategory&cid={cid}&start={start}&count={count}&from=360chrome"
                : $"http://wallpaper.apc.360.cn/index.php?c=WallPaper&a=search&kw={Uri.EscapeDataString(kw)}&start={start}&count={count}&from=360chrome";

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(25);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MotiWall/1.0 (+https://github.com/tonychen5577-tech/MotiWall)");
            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var items = new List<GalleryModel>();
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return items;

            foreach (var entry in data.EnumerateArray())
            {
                var id = GetStringProperty(entry, "id");
                var sourceUrl = GetStringProperty(entry, "url");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(sourceUrl))
                    continue;

                var thumbUrl = GetStringProperty(entry, "url_thumb");
                if (string.IsNullOrWhiteSpace(thumbUrl))
                    thumbUrl = sourceUrl;

                var utag = GetStringProperty(entry, "utag");
                var resolution = GetStringProperty(entry, "resolution") ?? string.Empty;
                var title = string.IsNullOrWhiteSpace(utag) ? $"360 #{id}" : utag.Trim();
                var desc = string.IsNullOrEmpty(resolution) ? "360 Wallpaper" : resolution;

                var info = new LivelyInfoModel
                {
                    Id = $"360_{id}",
                    Title = title,
                    Desc = desc,
                    Thumbnail = thumbUrl,
                    Preview = thumbUrl
                };

                var isInstalled = libraryVm.LibraryItems.Any(x =>
                    string.Equals(x.LivelyInfo.Id, info.Id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase));

                var model = new GalleryModel(info, isInstalled)
                {
                    SourceUrl = sourceUrl,
                    SourceFileName = GetFileNameFromUrl(sourceUrl, $"360_{id}.jpg")
                };
                _ = SetCacheImageAsync(model, thumbUrl);
                items.Add(model);
            }

            return items;
        }

        private async Task<List<GalleryModel>> FetchBingWallpapersAsync(int pageIndex, CancellationToken cancellationToken)
        {
            if (pageIndex > 0)
                return new List<GalleryModel>();

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(25);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MotiWall/1.0 (+https://github.com/tonychen5577-tech/MotiWall)");

            var hosts = IsZh ? new[] { BingCnBaseUrl, BingBaseUrl } : new[] { BingBaseUrl, BingCnBaseUrl };
            HttpResponseMessage response = null;
            string activeBase = hosts[0];
            Exception lastEx = null;
            foreach (var h in hosts)
            {
                try
                {
                    var resp = await client.GetAsync(h + BingArchivePath, cancellationToken);
                    resp.EnsureSuccessStatusCode();
                    response = resp;
                    activeBase = h;
                    break;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    lastEx = ex;
                }
            }
            if (response == null)
                throw lastEx ?? new HttpRequestException("Bing unreachable");

            using (response)
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

                var items = new List<GalleryModel>();
                if (!doc.RootElement.TryGetProperty("images", out var images) || images.ValueKind != JsonValueKind.Array)
                    return items;

                var keyword = SearchQuery?.Trim();
                foreach (var entry in images.EnumerateArray())
                {
                    var urlBase = GetStringProperty(entry, "urlbase");
                    var relUrl = !string.IsNullOrWhiteSpace(urlBase)
                        ? $"{urlBase}_1920x1080.jpg"
                        : GetStringProperty(entry, "url");

                    if (string.IsNullOrWhiteSpace(relUrl))
                        continue;

                    var sourceUrl = relUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                        ? relUrl
                        : activeBase + (relUrl.StartsWith("/") ? relUrl : "/" + relUrl);

                var thumbUrl = !string.IsNullOrWhiteSpace(urlBase)
                    ? $"{activeBase}{(urlBase.StartsWith("/") ? urlBase : "/" + urlBase)}_800x480.jpg"
                    : sourceUrl;

                var startDate = GetStringProperty(entry, "startdate") ?? DateTime.Now.ToString("yyyyMMdd");
                var title = GetStringProperty(entry, "title");
                if (string.IsNullOrWhiteSpace(title))
                    title = $"Bing {startDate}";
                var copyright = GetStringProperty(entry, "copyright") ?? (IsZh ? "Bing 每日壁纸 (1920x1080)" : "Bing Daily Wallpaper (1920x1080)");

                if (!string.IsNullOrWhiteSpace(keyword) &&
                    !title.Contains(keyword, StringComparison.OrdinalIgnoreCase) &&
                    !copyright.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var info = new LivelyInfoModel
                {
                    Id = $"bing_{startDate}",
                    Title = title,
                    Desc = copyright,
                    Thumbnail = thumbUrl,
                    Preview = thumbUrl
                };

                var isInstalled = libraryVm.LibraryItems.Any(x =>
                    string.Equals(x.LivelyInfo.Id, info.Id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Title, title, StringComparison.OrdinalIgnoreCase));

                var model = new GalleryModel(info, isInstalled)
                {
                    SourceUrl = sourceUrl,
                    SourceFileName = $"bing_{startDate}.jpg"
                };
                _ = SetCacheImageAsync(model, thumbUrl);
                    items.Add(model);
                }

                return items;
            }
        }

        private async Task SetCacheImageAsync(GalleryModel obj, string fallbackUrl)
        {
            try
            {
                var uri = new Uri(obj.LivelyInfo.Preview ?? obj.LivelyInfo.Thumbnail);
                var cached = await cacheService.GetFileFromCacheAsync(uri);
                obj.Image = !string.IsNullOrWhiteSpace(cached) ? cached : fallbackUrl;
            }
            catch
            {
                obj.Image = fallbackUrl;
            }
        }

        private RelayCommand<GalleryModel> _downloadCommand;
        public RelayCommand<GalleryModel> DownloadCommand =>
            _downloadCommand ??= new RelayCommand<GalleryModel>(async obj => await DownloadAndImportAsync(obj));

        private RelayCommand<GalleryModel> _cancelCommand;
        public RelayCommand<GalleryModel> CancelCommand =>
            _cancelCommand ??= new RelayCommand<GalleryModel>(obj =>
            {
                if (obj?.LivelyInfo?.Id != null && activeDownloads.TryGetValue(obj.LivelyInfo.Id, out var cts))
                    cts.Cancel();
            });

        private async Task DownloadAndImportAsync(GalleryModel obj)
        {
            if (obj == null || string.IsNullOrWhiteSpace(obj.SourceUrl) || obj.IsDownloading)
                return;

            var id = obj.LivelyInfo.Id;
            var cts = new CancellationTokenSource();
            activeDownloads[id] = cts;

            var tempDir = Path.Combine(Constants.CommonPaths.TempDir, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            var fileName = string.IsNullOrWhiteSpace(obj.SourceFileName) ? $"{id}.jpg" : obj.SourceFileName;
            var tempFile = Path.Combine(tempDir, fileName);

            try
            {
                obj.IsDownloading = true;
                obj.DownloadingProgress = 0;
                obj.DownloadingProgressText = "0/- MB";

                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromMinutes(3);

                using var response = await client.GetAsync(obj.SourceUrl, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                response.EnsureSuccessStatusCode();

                var totalBytes = response.Content.Headers.ContentLength ?? -1L;
                await using (var contentStream = await response.Content.ReadAsStreamAsync(cts.Token))
                await using (var fileStream = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                {
                    var buffer = new byte[81920];
                    long totalRead = 0;
                    int bytesRead;
                    while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, cts.Token)) > 0)
                    {
                        await fileStream.WriteAsync(buffer, 0, bytesRead, cts.Token);
                        totalRead += bytesRead;

                        var downloadedMb = totalRead / (1024f * 1024f);
                        var totalMb = totalBytes > 0 ? totalBytes / (1024f * 1024f) : 0f;
                        var progress = totalBytes > 0 ? (float)(totalRead * 100.0 / totalBytes) : 0f;

                        obj.DownloadingProgress = progress;
                        obj.DownloadingProgressText = totalBytes > 0
                            ? $"{downloadedMb:0.##}/{totalMb:0.##} MB"
                            : $"{downloadedMb:0.##} MB";
                    }
                }

                var imported = await libraryVm.AddWallpaperFile(tempFile, true);
                if (imported != null)
                {
                    obj.IsInstalled = true;
                }
            }
            catch (OperationCanceledException)
            {
                // Cancelled by user.
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to download/import wallpaper: {ex}");
                await dialogService.ShowDialogAsync(ex.Message, IsZh ? "下载失败" : "Download Failed", IsZh ? "确定" : "OK");
            }
            finally
            {
                activeDownloads.TryRemove(id, out _);
                cts.Dispose();
                obj.IsDownloading = false;
                obj.DownloadingProgress = 0;
                obj.DownloadingProgressText = "-/- MB";

                if (Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, true); } catch { }
                }
            }
        }

        private static string GetStringProperty(JsonElement element, string propertyName)
        {
            return element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
                ? prop.GetString()
                : null;
        }

        private static string GetFileNameFromUrl(string url, string fallback)
        {
            try
            {
                var name = Path.GetFileName(new Uri(url).AbsolutePath);
                return string.IsNullOrWhiteSpace(name) ? fallback : name;
            }
            catch
            {
                return fallback;
            }
        }
    }
}
