using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;
using LibrarySupport.Core.Services;
using LibrarySupport.Core.ViewModels;
using LibrarySupport.Core.ViewModels.Pages;
using LibrarySupport.Data.Demo;

namespace LibrarySupport.Tests;

internal sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;
    public string? ImageToPick { get; set; }
    public List<string> Messages { get; } = [];
    public List<string> Errors { get; } = [];
    public List<(string Message, string Title)> Confirms { get; } = [];

    public bool Confirm(string message, string title)
    {
        Confirms.Add((message, title));
        return ConfirmResult;
    }

    public void ShowMessage(string message) => Messages.Add(message);

    public void ShowError(string message) => Errors.Add(message);

    public string? PickImageFile() => ImageToPick;
}

internal sealed class FakeWindowService : IWindowService
{
    public List<User?> RegistrationDialogs { get; } = [];
    public bool DialogResult { get; set; }
    public List<string> OpenedLinks { get; } = [];
    public bool ExitCalled { get; private set; }

    public bool ShowUserRegistrationDialog(User? userToEdit = null)
    {
        RegistrationDialogs.Add(userToEdit);
        return DialogResult;
    }

    public void OpenLink(string url) => OpenedLinks.Add(url);

    public void ExitApplication() => ExitCalled = true;
}

/// <summary>기준 시각이 고정된 시계 (로컬 = UTC).</summary>
internal sealed class FixedTimeProvider(DateTime now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(now, TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>DB 대신 메모리 저장소 + 데모 데이터로 뷰모델을 조립합니다.</summary>
internal sealed class TestEnvironment : IPageFactory
{
    public static readonly DateTime Today = new(2026, 12, 21);

    public TestEnvironment(bool seed = true)
    {
        if (seed)
        {
            DemoData.Seed(Store, Today);
        }

        Books = new InMemoryBookRepository(Store);
        Users = new InMemoryUserRepository(Store);
        Rentals = new InMemoryRentalRepository(Store);
        Navigation = new NavigationService(this);
    }

    public InMemoryLibraryStore Store { get; } = new();
    public InMemoryBookRepository Books { get; }
    public InMemoryUserRepository Users { get; }
    public InMemoryRentalRepository Rentals { get; }
    public FakeDialogService Dialogs { get; } = new();
    public FakeWindowService Windows { get; } = new();
    public FixedTimeProvider Time { get; } = new(Today.AddHours(10));
    public NavigationService Navigation { get; }

    public TPage Create<TPage>() where TPage : PageViewModel => (TPage)(PageViewModel)(typeof(TPage).Name switch
    {
        nameof(HomePageViewModel) => new HomePageViewModel(Navigation, Books, Users, Rentals, Time),
        nameof(BookSearchPageViewModel) => new BookSearchPageViewModel(Books, Rentals, Dialogs, Windows, Navigation),
        nameof(BookRegisterPageViewModel) => new BookRegisterPageViewModel(Books, Dialogs, Navigation),
        nameof(UserSearchPageViewModel) => new UserSearchPageViewModel(Users, Rentals, Dialogs, Windows, Time),
        nameof(BookRentalPageViewModel) => new BookRentalPageViewModel(Users, Books, Rentals, Dialogs, Time),
        nameof(BookReturnPageViewModel) => new BookReturnPageViewModel(Rentals, Dialogs, Time),
        _ => throw new NotSupportedException(typeof(TPage).Name),
    });

    /// <summary>페이지를 만들고 첫 로드까지 끝낸 뒤 돌려줍니다.</summary>
    public async Task<TPage> LoadedAsync<TPage>(Action<TPage>? configure = null) where TPage : PageViewModel
    {
        var page = Create<TPage>();
        configure?.Invoke(page);
        await page.LoadAsync();
        return page;
    }

    public MainViewModel CreateMain() => new(Navigation, Windows, new DataSourceInfo("테스트", IsDemo: true));
}

/// <summary>예외 경로를 시험하기 위한 회원 저장소.</summary>
internal sealed class ThrowingUserRepository(Exception exception) : IUserRepository
{
    public Task<bool> CreateAsync(User user, CancellationToken cancellationToken = default) => throw exception;
    public Task<User?> GetAsync(string userPhone, CancellationToken cancellationToken = default) => throw exception;
    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default) => throw exception;
    public Task<IReadOnlyList<User>> SearchAsync(string? keyword, CancellationToken cancellationToken = default) => throw exception;
    public Task<bool> UpdateAsync(User user, CancellationToken cancellationToken = default) => throw exception;
    public Task<bool> DeleteAsync(string userPhone, CancellationToken cancellationToken = default) => throw exception;
}
