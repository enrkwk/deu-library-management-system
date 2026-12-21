using System.Windows;
using LibrarySupport.Core.Abstractions;
using Microsoft.Win32;

namespace LibrarySupport.App.Services;

internal sealed class DialogService : IDialogService
{
    public bool Confirm(string message, string title)
        => MessageBox.Show(ActiveWindow(), message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
           == MessageBoxResult.Yes;

    public void ShowMessage(string message)
        => MessageBox.Show(ActiveWindow(), message, string.Empty);

    public void ShowError(string message)
        => MessageBox.Show(ActiveWindow(), message, "확인", MessageBoxButton.OK, MessageBoxImage.Warning);

    public string? PickImageFile()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Image Files (*.bmp;*.jpg;*.jpeg;*.png)|*.bmp;*.jpg;*.jpeg;*.png",
            Title = "사진 업로드",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        };
        return dialog.ShowDialog(ActiveWindow()) == true ? dialog.FileName : null;
    }

    private static Window ActiveWindow()
        => Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
           ?? Application.Current.MainWindow;
}
