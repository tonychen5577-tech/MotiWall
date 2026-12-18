using Lively.Common.Helpers;
using Lively.Models.Services;
using Newtonsoft.Json.Linq;
using System;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Timer = System.Timers.Timer;

namespace Lively.Common.Services
{
    public sealed class GithubUpdaterService : IAppUpdaterService
    {
        private const string GitHubOwner = "tonychen5577-tech";
        private const string GitHubRepo = "MotiWall";
        // Cloudflare Pages static manifest primary URL (fast CDN in China & global).
        // Expected JSON format: { "version": "1.0.1", "fileName": "MotiWall-update-v1.0.1.zip", "url": "https://...", "changelog": "..." }
        private const string FallbackManifestUrl = "https://motiwalls.com/updates/version.json";

        //in milliseconds
        private readonly int fetchDelayError = 30 * 60 * 1000; //30min
        private readonly int fetchDelayRepeat = 12 * 60 * 60 * 1000; //12hr
        private readonly Timer retryTimer = new Timer();
        private static readonly HttpClient httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private static Architecture ProcessArch => RuntimeInformation.ProcessArchitecture;

        //public
        public AppUpdateStatus Status { get; private set; } = AppUpdateStatus.notchecked;
        public DateTime LastCheckTime { get; private set; } = DateTime.MinValue;
        public Version LastCheckVersion { get; private set; } = new Version(0, 0, 0, 0);
        public string LastCheckChangelog { get; private set; } = string.Empty;
        public Uri LastCheckUri { get; private set; }
        public string LastCheckFileName { get; private set; }

        public event EventHandler<AppUpdaterEventArgs> UpdateChecked;

        public GithubUpdaterService()
        {
            retryTimer.Elapsed += RetryTimer_Elapsed;
            //giving the retry delay is not reliable since it will reset if system sleeps/suspends.
            retryTimer.Interval = 5 * 60 * 1000;
        }

        /// <summary>
        /// Check for updates periodically.
        /// </summary>
        public void Start()
        {
            retryTimer.Start();
        }

        /// <summary>
        /// Stops periodic updates check.
        /// </summary>
        public void Stop()
        {
            if (retryTimer.Enabled)
            {
                retryTimer.Stop();
            }
        }

        private void RetryTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            if ((DateTime.Now - LastCheckTime).TotalMilliseconds > (Status != AppUpdateStatus.error ? fetchDelayRepeat : fetchDelayError))
            {
                _ = CheckUpdate(0);
            }
        }

        public async Task<AppUpdateStatus> CheckUpdate(int fetchDelay)
        {
            try
            {
                if (fetchDelay > 0)
                    await Task.Delay(fetchDelay);

                var (url, fileName, version, changelog) = await FetchLatestPackageAsync();
                LastCheckTime = DateTime.Now;

                if (version == null || url == null || string.IsNullOrEmpty(fileName))
                {
                    Status = AppUpdateStatus.uptodate;
                }
                else
                {
                    LastCheckVersion = version;
                    LastCheckUri = url;
                    LastCheckFileName = fileName;
                    LastCheckChangelog = changelog ?? string.Empty;

                    var currentVersion = NormalizeVersion(Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(1, 0, 0, 0));
                    var remoteVersion = NormalizeVersion(version);
                    Status = remoteVersion > currentVersion
                        ? AppUpdateStatus.available
                        : AppUpdateStatus.uptodate;

                    if (Status == AppUpdateStatus.available &&
                        lastMinPatchVersion != null &&
                        currentVersion < NormalizeVersion(lastMinPatchVersion) &&
                        lastFullUri != null &&
                        !string.IsNullOrWhiteSpace(lastFullFileName))
                    {
                        LastCheckUri = lastFullUri;
                        LastCheckFileName = lastFullFileName;
                        LastCheckChangelog =
                            "> ⚠️ 当前版本过旧，无法直接应用增量包，已自动切换为完整包升级（也可前往 https://motiwalls.com/ 下载）。\n" +
                            "> ⚠️ Current version is below the minimum patch baseline; switched to full package update.\n\n" +
                            LastCheckChangelog;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Update check failed: {ex.Message}");
                LastCheckTime = DateTime.Now;
                Status = AppUpdateStatus.error;
            }

            UpdateChecked?.Invoke(this, new AppUpdaterEventArgs(Status, LastCheckVersion, LastCheckTime, LastCheckUri, LastCheckFileName));
            return Status;
        }

        public async Task<(Uri Url, string FileName, Version AppVersion)> GetLatestRelease(bool isBeta)
        {
            var (url, fileName, version, _) = await FetchLatestPackageAsync();
            return (url, fileName, version);
        }

        private async Task<(Uri Url, string FileName, Version Version, string Changelog)> FetchLatestPackageAsync()
        {
            if (!string.IsNullOrWhiteSpace(FallbackManifestUrl))
            {
                try
                {
                    var manifest = await FetchFallbackManifestAsync();
                    if (manifest.Url != null && manifest.Version != null)
                        return manifest;
                }
                catch { /* Fallback to GitHub Releases */ }
            }

            var gitRelease = await GithubUtil.GetLatestRelease(GitHubOwner, GitHubRepo);
            var version = GithubUtil.GetVersion(gitRelease);
            // Prefer incremental patch archive (e.g. MotiWall-update-v1.0.1.zip), fallback to portable zip.
            var (fileName, url) = GithubUtil.GetAssetUrl(gitRelease, "MotiWall-update-");
            if (string.IsNullOrEmpty(url))
            {
                var arch = GetArchSetupString(ProcessArch);
                (fileName, url) = GithubUtil.GetAssetUrl(gitRelease, $"win-{arch}.zip");
            }
            return (string.IsNullOrEmpty(url) ? null : new Uri(url), fileName, version, gitRelease.Body ?? string.Empty);
        }

        private Version lastMinPatchVersion;
        private Uri lastFullUri;
        private string lastFullFileName;

        private async Task<(Uri Url, string FileName, Version Version, string Changelog)> FetchFallbackManifestAsync()
        {
            var json = await httpClient.GetStringAsync(FallbackManifestUrl);
            var obj = JObject.Parse(json);
            var verStr = Regex.Replace(obj["version"]?.ToString() ?? "0.0.0.0", "[A-Za-z ]", "");
            var version = Version.TryParse(verStr, out var parsed) ? parsed : null;
            var urlStr = obj["url"]?.ToString();
            var fileName = obj["fileName"]?.ToString();
            var changelog = obj["changelog"]?.ToString() ?? string.Empty;

            var minPatchStr = Regex.Replace(obj["minPatchVersion"]?.ToString() ?? "", "[A-Za-z ]", "");
            lastMinPatchVersion = Version.TryParse(minPatchStr, out var minParsed) ? minParsed : null;
            var fullUrlStr = obj["fullUrl"]?.ToString();
            lastFullUri = string.IsNullOrWhiteSpace(fullUrlStr) ? null : new Uri(fullUrlStr);
            lastFullFileName = obj["fullFileName"]?.ToString();

            return (string.IsNullOrEmpty(urlStr) ? null : new Uri(urlStr), fileName, version, changelog);
        }

        private static Version NormalizeVersion(Version v)
        {
            return new Version(
                Math.Max(0, v.Major),
                Math.Max(0, v.Minor),
                Math.Max(0, v.Build),
                Math.Max(0, v.Revision));
        }

        private static string GetArchSetupString(Architecture arch)
        {
            return arch switch
            {
                Architecture.X86 => "x86",
                Architecture.X64 => "x64",
                Architecture.Arm64 => "arm64",
                _ => throw new NotImplementedException(),
            };
        }
    }
}
