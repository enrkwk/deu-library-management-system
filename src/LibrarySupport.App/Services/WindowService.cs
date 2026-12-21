using System.Diagnostics;
using System.Windows;
using LibrarySupport.App.Views;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace LibrarySupport.App.Services;

internal sealed class WindowService(IServiceProvider services, IDialogService dialogs) : IWindowService
{
    public bool ShowUserRegistrationDialog(User? userToEdit = null)
    {
        var window = services.GetRequiredService<UserRegistrationWindow>();
        if (userToEdit is not null)
        {
            window.ViewModel.BeginEdit(userToEdit);
        }

        window.Owner = Application.Current.MainWindow;
        window.ShowDialog();
        return window.ViewModel.Saved;
    }

    public void OpenLink(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            dialogs.ShowError("http 또는 https 링크만 열 수 있습니다.");
            return;
        }

        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    public void ExitApplication() => Application.Current.Shutdown();
}
