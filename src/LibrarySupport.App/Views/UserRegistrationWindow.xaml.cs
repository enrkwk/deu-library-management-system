using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using LibrarySupport.Core.ViewModels;

namespace LibrarySupport.App.Views;

public partial class UserRegistrationWindow : Window
{
    private readonly UserRegistrationViewModel _viewModel;

    public UserRegistrationViewModel ViewModel => _viewModel;
    private bool _closeApproved;
    private bool _cancelPromptPending;

    public UserRegistrationWindow(UserRegistrationViewModel viewModel)
    {
        InitializeComponent();
        NativeMethods.UseRoundedCorners(this);
        _viewModel = viewModel;
        DataContext = viewModel;
        viewModel.CloseRequested += OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, EventArgs e)
    {
        _closeApproved = true;
        Close();
    }

    // Esc / Alt+F4 로 닫을 때도 기존처럼 "가입 중단" 확인을 거칩니다.
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_closeApproved)
        {
            e.Cancel = true;
            // Closing 처리 중에는 Close()를 다시 부를 수 없으므로 확인창은 다음 틱에 띄웁니다.
            if (!_cancelPromptPending)
            {
                _cancelPromptPending = true;
                Dispatcher.BeginInvoke(() =>
                {
                    _viewModel.CancelCommand.Execute(null);
                    _cancelPromptPending = false;
                });
            }
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.CloseRequested -= OnCloseRequested;
        base.OnClosed(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _viewModel.CancelCommand.Execute(null);
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
