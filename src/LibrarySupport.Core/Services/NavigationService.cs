using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.ViewModels.Pages;

namespace LibrarySupport.Core.Services;

public sealed class NavigationService(IPageFactory pageFactory) : INavigationService
{
    public PageViewModel? CurrentPage { get; private set; }

    public event EventHandler? Navigated;

    public TPage NavigateTo<TPage>(Action<TPage>? configure = null) where TPage : PageViewModel
    {
        var page = pageFactory.Create<TPage>();
        configure?.Invoke(page);
        CurrentPage = page;
        Navigated?.Invoke(this, EventArgs.Empty);

        // LoadAsync는 RunAsync로 감싸 예외를 화면 상태로 바꾸므로 기다리지 않아도 됩니다.
        page.LoadTask = page.LoadAsync();
        return page;
    }
}
