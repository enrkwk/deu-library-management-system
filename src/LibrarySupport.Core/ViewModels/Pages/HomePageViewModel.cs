using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>홈: 도서 검색창 + 현황 + 반납 확인이 필요한 대여.</summary>
public sealed partial class HomePageViewModel(
    INavigationService navigation,
    IBookRepository books,
    IUserRepository users,
    IRentalRepository rentals,
    TimeProvider time) : PageViewModel("홈")
{
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int BookCount { get; private set; }

    [ObservableProperty]
    public partial int UserCount { get; private set; }

    [ObservableProperty]
    public partial int RentedCount { get; private set; }

    [ObservableProperty]
    public partial int OverdueCount { get; private set; }

    /// <summary>지금 서가에 있는 도서 수 (보유 - 대여 중).</summary>
    [ObservableProperty]
    public partial int AvailableCount { get; private set; }

    /// <summary>대여 중이지만 연체되지 않은 도서 수.</summary>
    [ObservableProperty]
    public partial int OnTimeCount { get; private set; }

    /// <summary>연체 또는 반납 기한이 3일 이내인 대여, 급한 순으로 최대 5건.</summary>
    public ObservableCollection<RentalItem> Attention { get; } = [];

    public const int AttentionLimit = 5;

    public override Task LoadAsync() => RunAsync(async () =>
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        BookCount = (await books.GetAllAsync()).Count;
        UserCount = (await users.GetAllAsync()).Count;
        var active = await rentals.GetActiveAsync();
        var items = active.Select(r => new RentalItem(r, today)).ToList();
        RentedCount = items.Count;
        OverdueCount = items.Count(i => i.IsOverdue);
        OnTimeCount = RentedCount - OverdueCount;
        AvailableCount = Math.Max(0, BookCount - RentedCount);

        Attention.Clear();
        foreach (var item in items.Where(i => i.IsOverdue || i.IsDueSoon).OrderBy(i => i.DaysLeft).Take(AttentionLimit))
        {
            Attention.Add(item);
        }
    }, "현황을 불러오지 못했습니다");

    [RelayCommand]
    private void Search()
        => navigation.NavigateTo<BookSearchPageViewModel>(p => p.Keyword = SearchText.Trim());

    [RelayCommand]
    private void OpenBooks() => navigation.NavigateTo<BookSearchPageViewModel>();

    [RelayCommand]
    private void OpenUsers() => navigation.NavigateTo<UserSearchPageViewModel>();

    [RelayCommand]
    private void OpenRentals() => navigation.NavigateTo<BookReturnPageViewModel>();

    [RelayCommand]
    private void OpenOverdue() => navigation.NavigateTo<BookReturnPageViewModel>(p => p.OverdueOnly = true);
}
