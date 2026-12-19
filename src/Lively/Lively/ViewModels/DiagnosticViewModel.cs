using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lively.Common;
using Lively.Common.Helpers;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.Windows;

namespace Lively.ViewModels
{
    public partial class DiagnosticViewModel : ObservableObject
    {
        [RelayCommand]
        private void CreateLogFile()
        {
            var saveDlg = new SaveFileDialog
            {
                DefaultExt = ".zip",
                Filter = "Compressed archive (.zip)|*.zip",
                FileName = "motiwall_log_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
            };

            if (saveDlg.ShowDialog() == true)
                SaveLogFile(saveDlg.FileName);
        }

        [RelayCommand]
        private void OpenHelp()
        {
            LinkUtil.OpenBrowser("https://github.com/tonychen5577-tech/MotiWall/issues");
        }

        [RelayCommand]
        private void OpenEmailSupport()
        {
            LinkUtil.OpenBrowser("mailto:support@ansv.net?subject=MotiWall%20Support");
        }

        private static void SaveLogFile(string fileName)
        {
            try
            {
                LogUtil.ExtractLogFiles(fileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to generate log report:\n{ex.Message}", "MotiWall");
            }
        }
    }
}
