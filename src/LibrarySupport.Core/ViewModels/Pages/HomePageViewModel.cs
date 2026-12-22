using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>홈: 도서 검색창 + 서가 + 현황 + 반납 확인이 필요한 대여.</summary>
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

    /// <summary>서가에 보여줄 책. 보유 도서가 많으면 날마다 다른 구간을 보여줍니다.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ShelfItem> Shelf { get; private set; } = [];

    public const int ShelfLimit = 14;

    /// <summary>연체 또는 반납 기한이 3일 이내인 대여, 급한 순으로 최대 5건.</summary>
    public ObservableCollection<RentalItem> Attention { get; } = [];

    public const int AttentionLimit = 5;

    public override Task LoadAsync() => RunAsync(async () =>
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var allBooks = await books.GetAllAsync();
        BookCount = allBooks.Count;
        UserCount = (await users.GetAllAsync()).Count;
        var active = await rentals.GetActiveAsync();
        var items = active.Select(r => new RentalItem(r, today)).ToList();
        RentedCount = items.Count;
        OverdueCount = items.Count(i => i.IsOverdue);
        AvailableCount = Math.Max(0, BookCount - RentedCount);
        Shelf = PickShelf(allBooks, items, today);

        Attention.Clear();
        foreach (var item in items.Where(i => i.IsOverdue || i.IsDueSoon).OrderBy(i => i.DaysLeft).Take(AttentionLimit))
        {
            Attention.Add(item);
        }
    }, "현황을 불러오지 못했습니다");

    private static IReadOnlyList<ShelfItem> PickShelf(
        IReadOnlyList<Book> books, IReadOnlyList<RentalItem> rented, DateOnly today)
    {
        var byIsbn = rented.ToLookup(r => r.Rental.BookIsbn, StringComparer.Ordinal);
        var count = Math.Min(ShelfLimit, books.Count);
        var start = books.Count > ShelfLimit ? (int)((long)today.DayNumber * ShelfLimit % books.Count) : 0;
        return [.. Enumerable.Range(0, count)
            .Select(i => books[(start + i) % books.Count])
            .Select(b => new ShelfItem(b, byIsbn[b.BookIsbn].FirstOrDefault()))];
    }

    [RelayCommand]
    private void OpenShelfBook(ShelfItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        navigation.NavigateTo<BookSearchPageViewModel>(p => p.Keyword = item.Book.BookIsbn);
    }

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
