using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>도서조회 (기존 book_check).</summary>
public sealed partial class BookSearchPageViewModel(
    IBookRepository books,
    IRentalRepository rentals,
    IDialogService dialogs,
    IWindowService windows,
    INavigationService navigation) : PageViewModel("도서조회")
{
    [ObservableProperty]
    public partial string Keyword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<BookItem> Items { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand), nameof(OpenLinkCommand))]
    public partial BookItem? SelectedItem { get; set; }

    public override Task LoadAsync() => SearchAsync();

    [RelayCommand]
    private async Task SearchAsync() => await RunAsync(async () =>
    {
        var selectedIsbn = SelectedItem?.Book.BookIsbn;
        var found = await books.SearchAsync(Keyword);
        var rented = (await rentals.GetActiveAsync()).Select(r => r.BookIsbn).ToHashSet(StringComparer.Ordinal);
        Items = [.. found.Select(b => new BookItem(b, rented.Contains(b.BookIsbn)))];
        SelectedItem = Items.FirstOrDefault(i => i.Book.BookIsbn == selectedIsbn) ?? (Items.Count > 0 ? Items[0] : null);
        SetStatus(Keyword.Length == 0 ? $"전체 {Items.Count}권" : $"'{Keyword}' 검색 결과 {Items.Count}권");
    }, "도서를 불러오지 못했습니다");

    [RelayCommand]
    private void Register() => navigation.NavigateTo<BookRegisterPageViewModel>();

    private bool HasSelection() => SelectedItem is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Edit()
    {
        var book = SelectedItem!.Book;
        navigation.NavigateTo<BookRegisterPageViewModel>(p => p.BeginEdit(book));
    }

    private bool HasLink() => !string.IsNullOrWhiteSpace(SelectedItem?.Book.BookLink);

    [RelayCommand(CanExecute = nameof(HasLink))]
    private void OpenLink() => windows.OpenLink(SelectedItem!.Book.BookLink!);

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        var item = SelectedItem!;
        if (item.IsRented)
        {
            dialogs.ShowMessage("대여 중인 도서는 삭제할 수 없습니다. 먼저 반납 처리하세요.");
            return;
        }

        if (!dialogs.Confirm($"'{item.Book.BookTitle}' 도서를 삭제하시겠습니까?", "도서 삭제"))
        {
            return;
        }

        var deleted = false;
        if (await RunAsync(async () => deleted = await books.DeleteAsync(item.Book.BookIsbn), "삭제 실패"))
        {
            if (!deleted)
            {
                dialogs.ShowError("삭제할 도서를 찾지 못했습니다.");
            }

            SelectedItem = null;
            await SearchAsync();
        }
    }
}
