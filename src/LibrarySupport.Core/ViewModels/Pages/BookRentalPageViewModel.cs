using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>도서대여 (기존 book_rental): 회원 선택 → 도서 선택 → 대여.</summary>
public sealed partial class BookRentalPageViewModel(
    IUserRepository users,
    IBookRepository books,
    IRentalRepository rentals,
    IDialogService dialogs,
    TimeProvider time) : PageViewModel("도서대여")
{
    public const int DefaultLoanDays = 14;

    [ObservableProperty] public partial string MemberKeyword { get; set; } = string.Empty;
    [ObservableProperty] public partial IReadOnlyList<UserItem> Members { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RentCommand))]
    public partial UserItem? SelectedMember { get; set; }

    [ObservableProperty] public partial IReadOnlyList<RentalItem> MemberRentals { get; private set; } = [];

    [ObservableProperty] public partial string BookKeyword { get; set; } = string.Empty;
    [ObservableProperty] public partial IReadOnlyList<BookItem> Books { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RentCommand))]
    public partial BookItem? SelectedBook { get; set; }

    public IReadOnlyList<int> LoanDayOptions { get; } = [7, 14, 21, 30];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DueDateText))]
    public partial int LoanDays { get; set; } = DefaultLoanDays;

    private DateTime Today => time.GetLocalNow().Date;

    public string DueDateText => $"반납 예정일 {Today.AddDays(LoanDays):yyyy-MM-dd}";

    private IReadOnlyList<Models.RentalDetail> _activeRentals = [];

    public override Task LoadAsync() => RunAsync(async () =>
    {
        await LoadMembersCoreAsync();
        await LoadBooksCoreAsync();
        SetStatus("회원과 도서를 선택하세요.");
    }, "목록을 불러오지 못했습니다");

    [RelayCommand]
    private async Task SearchMembersAsync() => await RunAsync(LoadMembersCoreAsync, "회원을 불러오지 못했습니다");

    [RelayCommand]
    private async Task SearchBooksAsync() => await RunAsync(LoadBooksCoreAsync, "도서를 불러오지 못했습니다");

    private async Task LoadMembersCoreAsync()
    {
        var selected = SelectedMember?.User.UserPhone;
        _activeRentals = await rentals.GetActiveAsync();
        var counts = _activeRentals.GroupBy(r => r.UserPhone).ToDictionary(g => g.Key, g => g.Count());
        var found = await users.SearchAsync(MemberKeyword);
        Members = [.. found.Select(u => new UserItem(u, counts.GetValueOrDefault(u.UserPhone)))];
        SelectedMember = Members.FirstOrDefault(m => m.User.UserPhone == selected)
                         ?? (Members.Count == 1 ? Members[0] : null);
        OnSelectedMemberChanged(SelectedMember);
    }

    private async Task LoadBooksCoreAsync()
    {
        var selected = SelectedBook?.Book.BookIsbn;
        var rented = (await rentals.GetActiveAsync()).Select(r => r.BookIsbn).ToHashSet(StringComparer.Ordinal);
        var found = await books.SearchAsync(BookKeyword);
        Books = [.. found.Select(b => new BookItem(b, rented.Contains(b.BookIsbn)))];
        SelectedBook = Books.FirstOrDefault(b => b.Book.BookIsbn == selected);
    }

    partial void OnSelectedMemberChanged(UserItem? value)
    {
        var today = DateOnly.FromDateTime(Today);
        MemberRentals = value is null
            ? []
            : [.. _activeRentals.Where(r => r.UserPhone == value.User.UserPhone)
                .OrderBy(r => r.RentalReturnDate)
                .Select(r => new RentalItem(r, today))];
    }

    private bool CanRent() => SelectedMember is not null && SelectedBook is not null;

    [RelayCommand(CanExecute = nameof(CanRent))]
    private async Task RentAsync()
    {
        var member = SelectedMember!;
        var book = SelectedBook!;

        if (!member.IsActive)
        {
            dialogs.ShowError("탈퇴한 회원은 대여할 수 없습니다.");
            return;
        }

        if (MemberRentals.Any(r => r.IsOverdue))
        {
            dialogs.ShowError("연체 중인 도서가 있는 회원은 대여할 수 없습니다. 먼저 반납 처리하세요.");
            return;
        }

        if (book.IsRented)
        {
            dialogs.ShowError("이미 대여 중인 도서입니다.");
            return;
        }

        var due = Today.AddDays(LoanDays);
        var rentedOk = false;
        if (!await RunAsync(async () => rentedOk = await rentals.RentAsync(
                book.Book.BookIsbn, member.User.UserPhone, Today, due), "대여 실패"))
        {
            dialogs.ShowError(StatusMessage!);
            return;
        }

        if (!rentedOk)
        {
            dialogs.ShowError("이미 대여 중인 도서입니다.");
        }
        else
        {
            dialogs.ShowMessage($"{member.User.UserName}님께 '{book.Book.BookTitle}' 대여 완료\n반납 예정일: {due:yyyy-MM-dd}");
        }

        SelectedBook = null;
        await RunAsync(async () =>
        {
            await LoadMembersCoreAsync();
            await LoadBooksCoreAsync();
        }, "목록을 불러오지 못했습니다");

        if (rentedOk)
        {
            SetStatus($"대여 완료: {book.Book.BookTitle} → {member.User.UserName} (반납 예정 {due:yyyy-MM-dd})");
        }
    }
}
