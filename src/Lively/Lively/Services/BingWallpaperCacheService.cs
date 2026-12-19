using Lively.Common;
using Lively.Common.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Lively.Services
{
    public interface IBingWallpaperCacheService : IDisposable
    {
        void Start();
        void Stop();
    }

    /// <summary>
    /// Periodically fetches the last 8 days of 1920x1080 Bing wallpapers and caches them under custom-wallpapers/cache/.
    /// </summary>
    public sealed class BingWallpaperCacheService : IBingWallpaperCacheService
    {
        private const string BingArchiveApiUrl = "https://www.bing.com/HPImageArchive.aspx?format=js&idx=0&n=8&mkt=zh-CN";
        private const string BingBaseUrl = "https://www.bing.com";
        private static readonly string[] WallhavenCategories = { "111", "100", "010", "001" };
        private static readonly string[] Wallpaper360Categories = { "36", "9", "26", "15", "12" };
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(4);
        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        private readonly IHttpClientFactory httpClientFactory;
        private readonly IUserSettingsService userSettings;
        private readonly SemaphoreSlim syncLock = new(1, 1);
        private CancellationTokenSource cts;
        private Timer timer;
        private bool disposed;

        public BingWallpaperCacheService(IHttpClientFactory httpClientFactory, IUserSettingsService userSettings)
        {
            this.httpClientFactory = httpClientFactory;
            this.userSettings = userSettings;
        }

        public void Start()
        {
            if (disposed || timer != null)
                return;

            cts = new CancellationTokenSource();
            // Run once immediately on startup, then every 4 hours.
            timer = new Timer(_ => _ = RefreshAsync(cts.Token), null, TimeSpan.Zero, RefreshInterval);
        }

        public void Stop()
        {
            timer?.Change(Timeout.Infinite, Timeout.Infinite);
            timer?.Dispose();
            timer = null;

            cts?.Cancel();
            cts?.Dispose();
            cts = null;
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            Stop();
            syncLock.Dispose();
        }

        private async Task RefreshAsync(CancellationToken token)
        {
            if (!await syncLock.WaitAsync(0, token).ConfigureAwait(false))
                return;

            try
            {
                var cacheDir = ResolveCacheDirectory();
                Directory.CreateDirectory(cacheDir);

                var manifestPath = Path.Combine(cacheDir, "manifest.json");
                var existingManifest = LoadManifest(manifestPath);
                var updatedManifest = new Dictionary<string, string>(StringComparer.Ordinal);

                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(15);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("MotiWall/1.0 (+https://github.com/tonychen5577-tech/MotiWall)");

                // 1. Bing (China + Global)
                try
                {
                    using var response = await client.GetAsync(BingArchiveApiUrl, token).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();

                    await using var jsonStream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                    using var doc = await JsonDocument.ParseAsync(jsonStream, cancellationToken: token).ConfigureAwait(false);

                    if (doc.RootElement.TryGetProperty("images", out var images) && images.ValueKind == JsonValueKind.Array)
                    {
                        int idx = 0;
                        foreach (var item in images.EnumerateArray())
                        {
                            if (idx >= 8)
                                break;

                            token.ThrowIfCancellationRequested();

                            var imageUrl = Build1080pImageUrl(item);
                            if (string.IsNullOrWhiteSpace(imageUrl))
                            {
                                idx++;
                                continue;
                            }

                            var key = $"bing_{idx}";
                            var targetPath = Path.Combine(cacheDir, $"{key}.jpg");

                            bool alreadyCached =
                                File.Exists(targetPath) &&
                                new FileInfo(targetPath).Length > 0 &&
                                existingManifest.TryGetValue(key, out var cachedUrl) &&
                                string.Equals(cachedUrl, imageUrl, StringComparison.Ordinal);

                            if (!alreadyCached)
                            {
                                await DownloadFileAtomicallyAsync(client, imageUrl, targetPath, token).ConfigureAwait(false);
                            }

                            updatedManifest[key] = imageUrl;
                            idx++;
                        }
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Logger.Warn(ex, "Failed to sync Bing wallpaper cache.");
                }

                // 2. ANSV Curated Aerospace & Engineering (Cloudflare CDN)
                await SyncAnsvAeroAsync(client, cacheDir, existingManifest, updatedManifest, token).ConfigureAwait(false);
                SaveManifest(manifestPath, updatedManifest);
                MirrorCacheToLibrary(cacheDir);

                // 3. 360 Wallpapers (fast domestic CDN, run before Wallhaven)
                await Sync360CategoriesAsync(client, cacheDir, existingManifest, updatedManifest, token).ConfigureAwait(false);
                SaveManifest(manifestPath, updatedManifest);
                MirrorCacheToLibrary(cacheDir);

                // 3. Wallhaven (overseas / proxy)
                await SyncWallhavenCategoriesAsync(client, cacheDir, existingManifest, updatedManifest, token).ConfigureAwait(false);

                SaveManifest(manifestPath, updatedManifest);
                MirrorCacheToLibrary(cacheDir);
                Logger.Info($"Wallpaper cache sync completed ({updatedManifest.Count} items) -> {cacheDir}");
            }
            catch (OperationCanceledException)
            {
                // Expected during shutdown.
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Failed to sync Bing wallpaper cache.");
            }
            finally
            {
                syncLock.Release();
            }
        }

        private static async Task SyncWallhavenCategoriesAsync(
            HttpClient client,
            string cacheDir,
            Dictionary<string, string> existingManifest,
            Dictionary<string, string> updatedManifest,
            CancellationToken token)
        {
            foreach (var cat in WallhavenCategories)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var apiUrl = $"https://wallhaven.cc/api/v1/search?purity=100&sorting=toplist&categories={cat}&atleast=1920x1080&page=1";
                    using var resp = await client.GetAsync(apiUrl, token).ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                        continue;

                    await using var stream = await resp.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                    using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);

                    if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                        continue;

                    int idx = 0;
                    foreach (var item in data.EnumerateArray())
                    {
                        if (idx >= 8)
                            break;

                        token.ThrowIfCancellationRequested();
                        if (!item.TryGetProperty("path", out var pathProp) || pathProp.ValueKind != JsonValueKind.String)
                        {
                            idx++;
                            continue;
                        }

                        var imageUrl = pathProp.GetString();
                        if (string.IsNullOrWhiteSpace(imageUrl))
                        {
                            idx++;
                            continue;
                        }

                        var key = $"wh_{cat}_{idx}";
                        var targetPath = Path.Combine(cacheDir, $"{key}.jpg");
                        bool alreadyCached =
                            File.Exists(targetPath) &&
                            new FileInfo(targetPath).Length > 0 &&
                            existingManifest.TryGetValue(key, out var cachedUrl) &&
                            string.Equals(cachedUrl, imageUrl, StringComparison.Ordinal);

                        if (!alreadyCached)
                        {
                            await DownloadFileAtomicallyAsync(client, imageUrl, targetPath, token).ConfigureAwait(false);
                        }

                        updatedManifest[key] = imageUrl;
                        idx++;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.Warn(ex, $"Failed to sync Wallhaven category {cat}.");
                }
            }
        }

        private static async Task SyncAnsvAeroAsync(
            HttpClient client,
            string cacheDir,
            Dictionary<string, string> existingManifest,
            Dictionary<string, string> updatedManifest,
            CancellationToken token)
        {
            try
            {
                const string indexUrl = "https://motiwalls.com/wallpapers/index.json";
                using var resp = await client.GetAsync(indexUrl, token).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                    return;

                var rawJson = await resp.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
                await File.WriteAllBytesAsync(Path.Combine(cacheDir, "ansv_index.json"), rawJson, token).ConfigureAwait(false);
                using var doc = JsonDocument.Parse(rawJson);

                if (!doc.RootElement.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
                    return;

                int idx = 0;
                foreach (var item in items.EnumerateArray())
                {
                    if (idx >= 100)
                        break;

                    token.ThrowIfCancellationRequested();
                    var imageUrl = item.TryGetProperty("url", out var urlProp) && urlProp.ValueKind == JsonValueKind.String
                        ? urlProp.GetString()
                        : null;
                    if (string.IsNullOrWhiteSpace(imageUrl))
                    {
                        idx++;
                        continue;
                    }

                    var key = $"ansv_aero_{idx}";
                    var targetPath = Path.Combine(cacheDir, $"{key}.jpg");
                    bool alreadyCached =
                        File.Exists(targetPath) &&
                        new FileInfo(targetPath).Length > 0 &&
                        existingManifest.TryGetValue(key, out var cachedUrl) &&
                        string.Equals(cachedUrl, imageUrl, StringComparison.Ordinal);

                    if (!alreadyCached)
                    {
                        await DownloadFileAtomicallyAsync(client, imageUrl, targetPath, token).ConfigureAwait(false);
                    }

                    updatedManifest[key] = imageUrl;
                    idx++;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Failed to sync ANSV aerospace wallpaper cache.");
            }
        }

        private static async Task Sync360CategoriesAsync(
            HttpClient client,
            string cacheDir,
            Dictionary<string, string> existingManifest,
            Dictionary<string, string> updatedManifest,
            CancellationToken token)
        {
            foreach (var cid in Wallpaper360Categories)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var apiUrl = $"http://wallpaper.apc.360.cn/index.php?c=WallPaper&a=getAppsByCategory&cid={cid}&start=0&count=8&from=360chrome";
                    using var resp = await client.GetAsync(apiUrl, token).ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                        continue;

                    await using var stream = await resp.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                    using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);

                    if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                        continue;

                    int idx = 0;
                    foreach (var item in data.EnumerateArray())
                    {
                        if (idx >= 8)
                            break;

                        token.ThrowIfCancellationRequested();
                        var imageUrl = item.TryGetProperty("url", out var urlProp) && urlProp.ValueKind == JsonValueKind.String
                            ? urlProp.GetString()
                            : null;
                        if (string.IsNullOrWhiteSpace(imageUrl))
                        {
                            idx++;
                            continue;
                        }

                        var key = $"360_{cid}_{idx}";
                        var targetPath = Path.Combine(cacheDir, $"{key}.jpg");
                        bool alreadyCached =
                            File.Exists(targetPath) &&
                            new FileInfo(targetPath).Length > 0 &&
                            existingManifest.TryGetValue(key, out var cachedUrl) &&
                            string.Equals(cachedUrl, imageUrl, StringComparison.Ordinal);

                        if (!alreadyCached)
                        {
                            await DownloadFileAtomicallyAsync(client, imageUrl, targetPath, token).ConfigureAwait(false);
                        }

                        updatedManifest[key] = imageUrl;
                        idx++;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.Warn(ex, $"Failed to sync 360 category {cid}.");
                }
            }
        }

        private static string Build1080pImageUrl(JsonElement item)
        {
            string relativeOrFull = null;
            if (item.TryGetProperty("urlbase", out var urlBaseProp) && urlBaseProp.ValueKind == JsonValueKind.String)
            {
                var urlBase = urlBaseProp.GetString();
                if (!string.IsNullOrWhiteSpace(urlBase))
                    relativeOrFull = $"{urlBase}_1920x1080.jpg";
            }

            if (string.IsNullOrWhiteSpace(relativeOrFull) &&
                item.TryGetProperty("url", out var urlProp) &&
                urlProp.ValueKind == JsonValueKind.String)
            {
                relativeOrFull = urlProp.GetString();
            }

            if (string.IsNullOrWhiteSpace(relativeOrFull))
                return null;

            return relativeOrFull.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? relativeOrFull
                : BingBaseUrl + (relativeOrFull.StartsWith("/") ? relativeOrFull : "/" + relativeOrFull);
        }

        private static async Task DownloadFileAtomicallyAsync(HttpClient client, string url, string targetPath, CancellationToken token)
        {
            var tempPath = targetPath + ".tmp";
            using var resp = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();

            await using (var source = await resp.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
            await using (var dest = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await source.CopyToAsync(dest, token).ConfigureAwait(false);
            }

            File.Move(tempPath, targetPath, overwrite: true);
        }

        private void MirrorCacheToLibrary(string cacheDir)
        {
            try
            {
                var wpDir = userSettings?.Settings?.WallpaperDir;
                if (string.IsNullOrWhiteSpace(wpDir))
                    return;

                var libCacheDir = Path.Combine(wpDir, Constants.CommonPartialPaths.WallpaperInstallDir, "cache");
                if (string.Equals(Path.GetFullPath(cacheDir), Path.GetFullPath(libCacheDir), StringComparison.OrdinalIgnoreCase))
                    return;

                Directory.CreateDirectory(libCacheDir);
                foreach (var file in Directory.GetFiles(cacheDir, "*.jpg"))
                {
                    var dst = Path.Combine(libCacheDir, Path.GetFileName(file));
                    if (!File.Exists(dst) || new FileInfo(dst).Length != new FileInfo(file).Length ||
                        File.GetLastWriteTimeUtc(dst) < File.GetLastWriteTimeUtc(file))
                    {
                        File.Copy(file, dst, true);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Debug(ex, "Failed to mirror wallpaper cache to library.");
            }
        }

        private static string ResolveCacheDirectory()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var direct = Path.Combine(baseDir, "custom-wallpapers");
            if (Directory.Exists(direct))
                return Path.Combine(direct, "cache");

            var dir = new DirectoryInfo(baseDir);
            for (int i = 0; i < 8 && dir?.Parent != null; i++)
            {
                dir = dir.Parent;
                var candidate = Path.Combine(dir.FullName, "custom-wallpapers");
                if (Directory.Exists(candidate))
                    return Path.Combine(candidate, "cache");
            }

            return Path.Combine(direct, "cache");
        }

        private static Dictionary<string, string> LoadManifest(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return new Dictionary<string, string>(StringComparer.Ordinal);

                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                       ?? new Dictionary<string, string>(StringComparer.Ordinal);
            }
            catch
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }
        }

        private static void SaveManifest(string path, Dictionary<string, string> manifest)
        {
            try
            {
                var json = JsonSerializer.Serialize(manifest);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                Logger.Debug(ex, "Failed to write Bing cache manifest.");
            }
        }
    }
}
