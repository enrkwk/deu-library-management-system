using System.Windows;
using System.Windows.Input;
using LibrarySupport.Core.ViewModels;

namespace LibrarySupport.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        NativeMethods.UseRoundedCorners(this);
        DataContext = viewModel;
    }

    // 테두리 없는 창이라 상단 바를 잡고 옮길 수 있게 합니다.
    private void OnTitleBarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
