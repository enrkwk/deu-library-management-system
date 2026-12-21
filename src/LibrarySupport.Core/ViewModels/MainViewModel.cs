using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.ViewModels.Pages;

namespace LibrarySupport.Core.ViewModels;

/// <summary>메인 창 (기존 HomeView + HomePresenter).</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private const string UserRegisterTitle = "회원등록";

    private readonly INavigationService _navigation;
    private readonly IWindowService _windowService;
    private string? _menuTitleOverride;

    public MainViewModel(INavigationService navigation, IWindowService windowService, DataSourceInfo dataSource)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(dataSource);
        _navigation = navigation;
        _windowService = windowService;
        DataSource = dataSource;
        _navigation.Navigated += OnNavigated;
        _navigation.NavigateTo<HomePageViewModel>();
    }

    public DataSourceInfo DataSource { get; }

    public PageViewModel? CurrentPage => _navigation.CurrentPage;

    /// <summary>
    /// 상단 바와 "현재메뉴" 박스의 텍스트.
    /// 회원등록은 팝업이라 페이지는 그대로 두고 제목만 바뀝니다 (기존 동작과 동일).
    /// </summary>
    public string CurrentMenuTitle => _menuTitleOverride ?? CurrentPage?.Title ?? string.Empty;

    // 사이드바 아코디언. 기존 화면처럼 처음에는 모두 펼쳐져 있습니다.
    [ObservableProperty]
    public partial bool IsBookMenuExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsUserMenuExpanded { get; set; } = true;

    [ObservableProperty]
    public partial bool IsRentalMenuExpanded { get; set; } = true;

    [RelayCommand]
    private void ToggleBookMenu() => IsBookMenuExpanded = !IsBookMenuExpanded;

    [RelayCommand]
    private void ToggleUserMenu() => IsUserMenuExpanded = !IsUserMenuExpanded;

    [RelayCommand]
    private void ToggleRentalMenu() => IsRentalMenuExpanded = !IsRentalMenuExpanded;

    [RelayCommand]
    private void GoHome() => _navigation.NavigateTo<HomePageViewModel>();

    [RelayCommand]
    private void OpenBookSearch() => _navigation.NavigateTo<BookSearchPageViewModel>();

    [RelayCommand]
    private void OpenBookRegister() => _navigation.NavigateTo<BookRegisterPageViewModel>();

    [RelayCommand]
    private void OpenUserSearch() => _navigation.NavigateTo<UserSearchPageViewModel>();

    [RelayCommand]
    private void OpenBookRental() => _navigation.NavigateTo<BookRentalPageViewModel>();

    [RelayCommand]
    private void OpenBookReturn() => _navigation.NavigateTo<BookReturnPageViewModel>();

    [RelayCommand]
    private void OpenUserRegister()
    {
        _menuTitleOverride = UserRegisterTitle;
        OnPropertyChanged(nameof(CurrentMenuTitle));

        // 저장했으면 지금 보이는 화면의 목록·현황을 새로 고칩니다.
        if (_windowService.ShowUserRegistrationDialog() && CurrentPage is { } page)
        {
            page.LoadTask = page.LoadAsync();
        }
    }

    [RelayCommand]
    private void Exit() => _windowService.ExitApplication();

    private void OnNavigated(object? sender, EventArgs e)
    {
        _menuTitleOverride = null;
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(CurrentMenuTitle));
    }
}
