using Lively.Common;
using Lively.Common.Extensions;
using Lively.Common.Helpers;
using Lively.Grpc.Client;
using Lively.Models.Enums;
using Lively.UI.Shared.ViewModels;
using Lively.UI.WinUI.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Windows.UI;

namespace Lively.UI.WinUI.Views.Pages
{
    public sealed partial class AppUpdateView : Page
    {
        private readonly AppUpdateViewModel viewModel;

        public AppUpdateView()
        {
            this.InitializeComponent();
            this.viewModel = App.Services.GetRequiredService<AppUpdateViewModel>();
            this.DataContext = this.viewModel;

            InitializeWebView2Async().Await(() => { }, 
                (ex) => viewModel.UpdateChangelogError = $"Exception: {ex.GetType().Name}\nMessage: {ex.Message}");
        }

        private async Task InitializeWebView2Async()
        {
            if (!viewModel.IsWebView2Available)
                return;

            var options = new CoreWebView2EnvironmentOptions();
            // WebView2 runs outside the packaged sandbox, so we must redirect paths to the packaged LocalCache if it exists.
            // This workaround addresses a known issue on Windows 10 22H2, where WebView2 does not automatically pick up the redirected path.
            var resolvedTempWebView2Dir = PackageUtil.ValidateAndResolvePath(Constants.CommonPaths.TempWebView2Dir);
            var userDataDir = Path.Combine(resolvedTempWebView2Dir, Assembly.GetExecutingAssembly().GetName().Name);
            var webView2Environment = await CoreWebView2Environment.CreateWithOptionsAsync(null, userDataDir, options);
            await WebView.EnsureCoreWebView2Async(webView2Environment);
        }

        // ref: https://github.com/MicrosoftEdge/WebView2Samples
        private void WebView_CoreWebView2Initialized(WebView2 sender, CoreWebView2InitializedEventArgs args)
        {
            if (args.Exception != null)
            {
                viewModel.UpdateChangelogError = $"Exception: {args.Exception.GetType().Name}\nMessage: {args.Exception.Message}";
            }
            else
            {
                // Set website to reflect app interface
                var isDark = App.Services.GetRequiredService<IUserSettingsClient>().Settings.ApplicationTheme switch
                {
                    AppTheme.Light => false,
                    AppTheme.Dark => true,
                    _ => true,
                };
                WebView.NavigateToString(BuildChangelogHtml(isDark));

                WebView.CoreWebView2.NewWindowRequested += CoreWebView2_NewWindowRequested;
                // Theme need to set css, ref: https://github.com/MicrosoftEdge/WebView2Feedback/issues/4426
                WebView.CoreWebView2.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Auto;
                // Don't allow contextmenu and devtools
                WebView.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
                WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            }
        }

        private void CoreWebView2_NewWindowRequested(Microsoft.Web.WebView2.Core.CoreWebView2 sender, Microsoft.Web.WebView2.Core.CoreWebView2NewWindowRequestedEventArgs args)
        {
            // Prevent popups
            if (!args.IsUserInitiated)
                return;

            // Open hyperlinks in default browser
            args.Handled = true;
            LinkUtil.OpenBrowser(args.Uri);
        }

        private void WebView_NavigationStarting(WebView2 sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationStartingEventArgs args)
        {

            // Stay in page
            // livelywallpaper.net is a redirect, allow for now.
            //if (args.IsRedirected)
            //{
            //    args.Cancel = true;
            //    return;
            //}

            WebViewProgress.Visibility = Visibility.Visible;
        }

        private void WebView_NavigationCompleted(WebView2 sender, CoreWebView2NavigationCompletedEventArgs args)
        {
            WebViewProgress.Visibility = Visibility.Collapsed;
        }

        private string BuildChangelogHtml(bool isDark)
        {
            var bg = isDark ? "#1e1e1e" : "#fafafa";
            var card = isDark ? "#282828" : "#ffffff";
            var fg = isDark ? "#f3f4f6" : "#111827";
            var muted = isDark ? "#9ca3af" : "#6b7280";
            var border = isDark ? "rgba(255,255,255,0.1)" : "rgba(0,0,0,0.08)";
            var isZh = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);
            var rawNotes = string.IsNullOrWhiteSpace(viewModel.LastCheckChangelog)
                ? (isZh
                    ? "当前已是最新版本，或尚未拉取到新的 Release 更新日志。\n你可以随时点击下方“检查更新”，或前往 GitHub Releases 查看完整发布历史。"
                    : "You are on the latest version, or no new release notes have been fetched yet.\nClick \"Check for Updates\" below or visit GitHub Releases for full history.")
                : viewModel.LastCheckChangelog;
            var encodedNotes = System.Net.WebUtility.HtmlEncode(rawNotes).Replace("\r\n", "\n").Replace("\n", "<br/>");
            var heading = isZh ? "MotiWall 更新说明" : "MotiWall Release Notes";
            var curLabel = isZh ? "当前版本" : "Current";
            var latestLabel = isZh ? "最新版本" : "Latest";

            return $@"<!DOCTYPE html>
<html lang=""{(isZh ? "zh-CN" : "en")}"">
<head>
<meta charset=""utf-8""/>
<style>
  body {{ margin:0; padding:28px 32px 180px; background:{bg}; color:{fg}; font-family:'Segoe UI','Microsoft YaHei',sans-serif; line-height:1.65; }}
  .card {{ max-width:860px; margin:0 auto; background:{card}; border:1px solid {border}; border-radius:12px; padding:24px 28px; }}
  h1 {{ margin:0 0 8px; font-size:22px; font-weight:600; }}
  .meta {{ color:{muted}; font-size:13px; margin-bottom:20px; }}
  .notes {{ font-size:14px; white-space:normal; word-break:break-word; padding:16px; border-radius:8px; background:{(isDark ? "rgba(0,0,0,0.22)" : "rgba(0,0,0,0.03)")}; border:1px solid {border}; }}
  a {{ color:#60a5fa; text-decoration:none; }}
  a:hover {{ text-decoration:underline; }}
</style>
</head>
<body>
  <div class=""card"">
    <h1>{heading}</h1>
    <div class=""meta"">{curLabel}: {System.Net.WebUtility.HtmlEncode(viewModel.AppVersionText)} &nbsp;|&nbsp; {latestLabel}: {System.Net.WebUtility.HtmlEncode(viewModel.LatestVersionText)} &nbsp;|&nbsp; <a href=""https://github.com/tonychen5577-tech/MotiWall/releases"" target=""_blank"">GitHub Releases</a></div>
    <div class=""notes"">{encodedNotes}</div>
  </div>
</body>
</html>";
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            BackgroundGridShadow.Receivers.Add(BackgroundGrid);
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            WebView.Close();
        }
    }
}
