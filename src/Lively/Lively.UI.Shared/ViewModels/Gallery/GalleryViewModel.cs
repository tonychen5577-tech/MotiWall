using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.WinUI.Collections;
using Lively.Common;
using Lively.Common.Services;
using Lively.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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
        private const string WallhavenSearchUrl = "https://wallhaven.cc/api/v1/search?purity=100&sorting=toplist";
        private const string BingArchiveUrl = "https://www.bing.com/HPImageArchive.aspx?format=js&idx=0&n=8&mkt=zh-CN";
        private const string BingBaseUrl = "https://www.bing.com";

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

        public GalleryViewModel(IHttpClientFactory httpClientFactory,
            LibraryViewModel libraryVm,
            IDialogService dialogService,
            IDispatcherService dispatcher,
            ICacheService cacheService)
        {
            this.httpClientFactory = httpClientFactory;
            this.libraryVm = libraryVm;
            this.dialogService = dialogService;
            this.cacheService = cacheService;
            this.dispatcher = dispatcher;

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

        partial void OnSelectedCategoryIndexChanged(int value)
        {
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
                return SelectedCategoryIndex == 1
                    ? await FetchBingWallpapersAsync(pageIndex, cancellationToken)
                    : await FetchWallhavenWallpapersAsync(pageIndex, cancellationToken);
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

        private async Task<List<GalleryModel>> FetchWallhavenWallpapersAsync(int pageIndex, CancellationToken cancellationToken)
        {
            var url = $"{WallhavenSearchUrl}&page={pageIndex + 1}";
            if (!string.IsNullOrWhiteSpace(SearchQuery))
                url += $"&q={Uri.EscapeDataString(SearchQuery.Trim())}";

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(20);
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

        private async Task<List<GalleryModel>> FetchBingWallpapersAsync(int pageIndex, CancellationToken cancellationToken)
        {
            if (pageIndex > 0)
                return new List<GalleryModel>();

            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(20);
            using var response = await client.GetAsync(BingArchiveUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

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
                    : BingBaseUrl + (relUrl.StartsWith("/") ? relUrl : "/" + relUrl);

                var thumbUrl = !string.IsNullOrWhiteSpace(urlBase)
                    ? $"{BingBaseUrl}{(urlBase.StartsWith("/") ? urlBase : "/" + urlBase)}_800x480.jpg"
                    : sourceUrl;

                var startDate = GetStringProperty(entry, "startdate") ?? DateTime.Now.ToString("yyyyMMdd");
                var title = GetStringProperty(entry, "title");
                if (string.IsNullOrWhiteSpace(title))
                    title = $"Bing {startDate}";
                var copyright = GetStringProperty(entry, "copyright") ?? "Bing 每日壁纸 (1920x1080)";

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

            Directory.CreateDirectory(Constants.CommonPaths.TempDir);
            var fileName = string.IsNullOrWhiteSpace(obj.SourceFileName) ? $"{id}.jpg" : obj.SourceFileName;
            var tempFile = Path.Combine(Constants.CommonPaths.TempDir, $"{Guid.NewGuid():N}_{fileName}");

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
                await dialogService.ShowDialogAsync(ex.Message, "下载失败", "确定");
            }
            finally
            {
                activeDownloads.TryRemove(id, out _);
                cts.Dispose();
                obj.IsDownloading = false;
                obj.DownloadingProgress = 0;
                obj.DownloadingProgressText = "-/- MB";

                if (File.Exists(tempFile))
                {
                    try { File.Delete(tempFile); } catch { }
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
