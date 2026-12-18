using Lively.UI.Shared.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.IO;

namespace Lively.UI.WinUI.Views.Pages.Settings
{
    public sealed partial class SettingsGeneralView : Page
    {
        private readonly SettingsGeneralViewModel viewModel;

        public SettingsGeneralView()
        {
            this.InitializeComponent();
            this.viewModel = App.Services.GetRequiredService<SettingsGeneralViewModel>();
            this.DataContext = viewModel;
        }

        private void CreateShortcutBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var exePath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "MotiWall.exe"));
                if (!File.Exists(exePath))
                {
                    exePath = Path.Combine(AppContext.BaseDirectory, "MotiWall.exe");
                }
                if (!File.Exists(exePath))
                {
                    CreateShortcutBtn.Content = "未找到 MotiWall.exe";
                    return;
                }

                var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var shortcutPath = Path.Combine(desktopDir, "MotiWall.lnk");
                var shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null)
                {
                    CreateShortcutBtn.Content = "创建失败";
                    return;
                }

                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = exePath;
                shortcut.WorkingDirectory = Path.GetDirectoryName(exePath);
                shortcut.IconLocation = $"{exePath},0";
                shortcut.Description = "MotiWall — 免费开源 Windows 动态壁纸桌面工作台";
                shortcut.Save();

                CreateShortcutBtn.Content = "已创建到桌面 / Created ✓";
            }
            catch
            {
                CreateShortcutBtn.Content = "创建失败 / Failed";
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            viewModel.OnClose();
        }
    }
}
