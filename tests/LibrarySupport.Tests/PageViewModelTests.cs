using LibrarySupport.Core.Models;
using LibrarySupport.Core.ViewModels.Pages;

namespace LibrarySupport.Tests;

// 데모 데이터 기준 (2026-12-21):
//  도서 12권, 회원 6명(정우진 탈퇴), 대여 중 5건 중 연체 2건(이서연: 알고리즘 기초, 운영체제의 이해)
public class HomePageTests
{
    [Fact]
    public async Task Load_shows_library_statistics()
    {
        var home = await new TestEnvironment().LoadedAsync<HomePageViewModel>();

        Assert.Equal(12, home.BookCount);
        Assert.Equal(6, home.UserCount);
        Assert.Equal(5, home.RentedCount);
        Assert.Equal(2, home.OverdueCount);
        Assert.Equal(7, home.AvailableCount);
    }

    [Fact]
    public async Task Load_lists_overdue_and_due_soon_rentals_most_urgent_first()
    {
        var home = await new TestEnvironment().LoadedAsync<HomePageViewModel>();

        // 시드: 연체 6일, 연체 2일, D-1 (D-9, D-12는 여유가 있어 빠짐)
        Assert.Equal([-6, -2, 1], home.Attention.Select(i => i.DaysLeft));
        Assert.All(home.Attention, i => Assert.True(i.IsOverdue || i.IsDueSoon));
    }

    [Fact]
    public async Task Shelf_shows_every_book_and_leaves_gaps_for_rented_ones()
    {
        var env = new TestEnvironment();
        var home = await env.LoadedAsync<HomePageViewModel>();

        Assert.Equal(12, home.Shelf.Count);
        Assert.Equal(5, home.Shelf.Count(b => b.IsOut));
        Assert.Equal(2, home.Shelf.Count(b => b.IsOverdue));

        home.OpenShelfBookCommand.Execute(home.Shelf[0]);
        var page = Assert.IsType<BookSearchPageViewModel>(env.Navigation.CurrentPage);
        Assert.Equal(home.Shelf[0].Book.BookIsbn, page.Keyword);
    }

    [Fact]
    public void Overdue_card_opens_return_page_filtered()
    {
        var env = new TestEnvironment();
        env.Create<HomePageViewModel>().OpenOverdueCommand.Execute(null);

        var page = Assert.IsType<BookReturnPageViewModel>(env.Navigation.CurrentPage);
        Assert.True(page.OverdueOnly);
    }
}

public class BookSearchPageTests
{
    private readonly TestEnvironment _env = new();

    [Fact]
    public async Task Search_matches_title_author_and_marks_rented_books()
    {
        var page = await _env.LoadedAsync<BookSearchPageViewModel>();
        Assert.Equal(12, page.Items.Count);
        Assert.Equal(5, page.Items.Count(i => i.IsRented));

        page.Keyword = "가람";
        await page.SearchCommand.ExecuteAsync(null);
        Assert.Equal(3, page.Items.Count);

        page.Keyword = "알고리즘";
        await page.SearchCommand.ExecuteAsync(null);
        var item = Assert.Single(page.Items);
        Assert.True(item.IsRented);
        Assert.Equal("대여중", item.StatusText);
    }

    [Fact]
    public async Task Delete_is_blocked_while_rented()
    {
        var page = await _env.LoadedAsync<BookSearchPageViewModel>(p => p.Keyword = "알고리즘");

        await page.DeleteCommand.ExecuteAsync(null);

        Assert.Contains("대여 중인 도서는 삭제할 수 없습니다", Assert.Single(_env.Dialogs.Messages), StringComparison.Ordinal);
        Assert.NotNull(await _env.Books.GetAsync("9790000000035"));
    }

    [Fact]
    public async Task Delete_removes_available_book_after_confirmation()
    {
        var page = await _env.LoadedAsync<BookSearchPageViewModel>(p => p.Keyword = "정원");

        await page.DeleteCommand.ExecuteAsync(null);

        Assert.Null(await _env.Books.GetAsync("9790000000127"));
        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Edit_opens_register_page_in_edit_mode()
    {
        var page = await _env.LoadedAsync<BookSearchPageViewModel>(p => p.Keyword = "정원");

        page.EditCommand.Execute(null);

        var edit = Assert.IsType<BookRegisterPageViewModel>(_env.Navigation.CurrentPage);
        Assert.True(edit.IsEditMode);
        Assert.Equal("작은 정원 가꾸기", edit.BookTitle);
        Assert.Equal("18000", edit.Price);
    }
}

public class BookRegisterPageTests
{
    private readonly TestEnvironment _env = new();

    [Fact]
    public async Task Register_creates_book_and_clears_form()
    {
        var page = _env.Create<BookRegisterPageViewModel>();
        page.Isbn = "979-11-0000-200-1";
        page.BookTitle = " 새 책 ";
        page.Price = "12,000";

        await page.SaveCommand.ExecuteAsync(null);

        var saved = await _env.Books.GetAsync("979-11-0000-200-1");
        Assert.Equal("새 책", saved!.BookTitle);
        Assert.Equal(12000, saved.BookPrice);
        Assert.Empty(page.Isbn);
        Assert.Single(_env.Dialogs.Messages);
    }

    [Theory]
    [InlineData("", "책", "", "ISBN을 입력하세요.")]
    [InlineData("12345", "책", "", "10자리 또는 13자리")]
    [InlineData("9791100002001", "", "", "제목을 입력하세요.")]
    [InlineData("9791100002001", "책", "-5", "가격은 0 이상")]
    public async Task Register_validates_input(string isbn, string title, string price, string expected)
    {
        var page = _env.Create<BookRegisterPageViewModel>();
        page.Isbn = isbn;
        page.BookTitle = title;
        page.Price = price;

        await page.SaveCommand.ExecuteAsync(null);

        Assert.Contains(expected, Assert.Single(_env.Dialogs.Errors), StringComparison.Ordinal);
        Assert.Equal(12, (await _env.Books.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Register_rejects_duplicate_isbn()
    {
        var page = _env.Create<BookRegisterPageViewModel>();
        page.Isbn = "9790000000011";
        page.BookTitle = "중복";

        await page.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["이미 등록된 ISBN입니다."], _env.Dialogs.Errors);
        Assert.Equal("C# 프로그래밍 입문", (await _env.Books.GetAsync("9790000000011"))!.BookTitle);
    }

    [Fact]
    public async Task Edit_updates_book_and_returns_to_search()
    {
        var page = _env.Create<BookRegisterPageViewModel>();
        page.BeginEdit((await _env.Books.GetAsync("9790000000011"))!);
        page.Price = "30000";

        await page.SaveCommand.ExecuteAsync(null);

        Assert.Equal(30000, (await _env.Books.GetAsync("9790000000011"))!.BookPrice);
        var search = Assert.IsType<BookSearchPageViewModel>(_env.Navigation.CurrentPage);
        Assert.Equal("9790000000011", search.Keyword);
    }
}

public class UserSearchPageTests
{
    private readonly TestEnvironment _env = new();

    [Fact]
    public async Task Selecting_user_shows_their_rentals_with_overdue()
    {
        var page = await _env.LoadedAsync<UserSearchPageViewModel>(p => p.Keyword = "이서연");

        var user = Assert.Single(page.Items);
        Assert.Equal(2, user.ActiveRentalCount);
        Assert.Equal(2, page.SelectedRentals.Count);
        Assert.All(page.SelectedRentals, r => Assert.True(r.IsOverdue));
    }

    [Fact]
    public async Task Withdrawal_is_blocked_while_user_has_rentals()
    {
        var page = await _env.LoadedAsync<UserSearchPageViewModel>(p => p.Keyword = "김민준");

        await page.ToggleWithdrawalCommand.ExecuteAsync(null);

        Assert.Single(_env.Dialogs.Messages);
        Assert.Equal(UserStatus.Active, (await _env.Users.GetAsync("010-1000-0001"))!.UserWithDr);
    }

    [Fact]
    public async Task Withdrawal_toggle_and_delete_for_user_without_rentals()
    {
        var page = await _env.LoadedAsync<UserSearchPageViewModel>(p => p.Keyword = "한소율");
        Assert.Equal("탈퇴 처리", page.WithdrawalText);

        await page.ToggleWithdrawalCommand.ExecuteAsync(null);
        Assert.Equal(UserStatus.Withdrawn, (await _env.Users.GetAsync("010-1000-0006"))!.UserWithDr);
        Assert.Equal("탈퇴 취소", page.WithdrawalText);

        await page.DeleteCommand.ExecuteAsync(null);
        Assert.Null(await _env.Users.GetAsync("010-1000-0006"));
    }

    [Fact]
    public async Task Edit_opens_dialog_with_selected_user_and_refreshes_when_saved()
    {
        var page = await _env.LoadedAsync<UserSearchPageViewModel>(p => p.Keyword = "한소율");
        _env.Windows.DialogResult = true;

        await page.EditCommand.ExecuteAsync(null);

        Assert.Equal("010-1000-0006", Assert.Single(_env.Windows.RegistrationDialogs)!.UserPhone);
    }
}

public class BookRentalPageTests
{
    private readonly TestEnvironment _env = new();

    private async Task<BookRentalPageViewModel> SelectAsync(string member, string book)
    {
        var page = await _env.LoadedAsync<BookRentalPageViewModel>();
        page.MemberKeyword = member;
        await page.SearchMembersCommand.ExecuteAsync(null);
        page.BookKeyword = book;
        await page.SearchBooksCommand.ExecuteAsync(null);
        page.SelectedBook = Assert.Single(page.Books);
        return page;
    }

    [Fact]
    public async Task Rent_creates_rental_with_due_date()
    {
        var page = await SelectAsync("최하은", "정원");
        page.LoanDays = 7;

        await page.RentCommand.ExecuteAsync(null);

        var rental = Assert.Single(await _env.Rentals.GetActiveByUserAsync("010-1000-0004"), r => r.BookIsbn == "9790000000127");
        Assert.Equal(TestEnvironment.Today, rental.RentalDate);
        Assert.Equal(TestEnvironment.Today.AddDays(7), rental.RentalReturnDate);
        Assert.Equal(2, page.MemberRentals.Count);
        Assert.True(Assert.Single(page.Books).IsRented);
    }

    [Theory]
    [InlineData("정우진", "정원", "탈퇴한 회원")]
    [InlineData("이서연", "정원", "연체 중인 도서")]
    [InlineData("최하은", "알고리즘", "이미 대여 중인 도서")]
    public async Task Rent_is_refused(string member, string book, string expected)
    {
        var page = await SelectAsync(member, book);

        await page.RentCommand.ExecuteAsync(null);

        Assert.Contains(expected, Assert.Single(_env.Dialogs.Errors), StringComparison.Ordinal);
        Assert.Equal(5, (await _env.Rentals.GetActiveAsync()).Count);
    }

    [Fact]
    public async Task Rent_command_needs_member_and_book()
    {
        var page = await _env.LoadedAsync<BookRentalPageViewModel>();
        Assert.False(page.RentCommand.CanExecute(null));
    }
}

public class BookReturnPageTests
{
    private readonly TestEnvironment _env = new();

    [Fact]
    public async Task Lists_active_rentals_most_urgent_first_and_filters_overdue()
    {
        var page = await _env.LoadedAsync<BookReturnPageViewModel>();
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(2, page.OverdueCount);
        Assert.Equal("연체 6일", page.Items[0].DueText);

        page.OverdueOnly = true;
        Assert.Equal(2, page.Items.Count);
        Assert.All(page.Items, r => Assert.True(r.IsOverdue));
    }

    [Fact]
    public async Task Return_marks_rental_returned_and_reports_overdue_days()
    {
        var page = await _env.LoadedAsync<BookReturnPageViewModel>(p => p.Keyword = "알고리즘");
        page.SelectedItem = Assert.Single(page.Items);

        await page.ReturnCommand.ExecuteAsync(null);

        Assert.Contains("6일 연체", Assert.Single(_env.Dialogs.Messages), StringComparison.Ordinal);
        Assert.Empty(page.Items);
        Assert.Equal(4, (await _env.Rentals.GetActiveAsync()).Count);
    }
}

public class InMemoryRentalRepositoryTests
{
    [Fact]
    public async Task Rent_refuses_book_already_rented_and_allows_after_return()
    {
        var env = new TestEnvironment(seed: false);
        var today = TestEnvironment.Today;

        Assert.True(await env.Rentals.RentAsync("1", "a", today, today.AddDays(14)));
        Assert.False(await env.Rentals.RentAsync("1", "b", today, today.AddDays(14)));

        var seq = Assert.Single(await env.Rentals.GetActiveAsync()).RentalSeq;
        Assert.True(await env.Rentals.ReturnAsync(seq, today));
        Assert.False(await env.Rentals.ReturnAsync(seq, today));
        Assert.True(await env.Rentals.RentAsync("1", "b", today, today.AddDays(14)));
    }
}
