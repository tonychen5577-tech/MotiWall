using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lively.Common;

namespace Lively.UI.Shared.ViewModels
{
    public partial class AboutViewModel : ObservableObject
    {
        [RelayCommand]
        private void OpenWebsite()
        {
            LinkUtil.OpenBrowser("https://github.com/tonychen5577-tech/MotiWall");
        }
    }
}
