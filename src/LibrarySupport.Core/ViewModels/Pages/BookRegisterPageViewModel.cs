using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>도서등록 (기존 book_enroll). 도서조회에서 수정으로 들어오면 수정 모드.</summary>
public sealed partial class BookRegisterPageViewModel(
    IBookRepository books,
    IDialogService dialogs,
    INavigationService navigation) : PageViewModel("도서등록")
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SaveText), nameof(ResetText))]
    public partial bool IsEditMode { get; private set; }

    public string Heading => IsEditMode ? "도서 정보 수정" : "새 도서 등록";
    public string SaveText => IsEditMode ? "수정 저장" : "등록";
    public string ResetText => IsEditMode ? "취소" : "초기화";

    [ObservableProperty] public partial string Isbn { get; set; } = string.Empty;
    [ObservableProperty] public partial string BookTitle { get; set; } = string.Empty;
    [ObservableProperty] public partial string Author { get; set; } = string.Empty;
    [ObservableProperty] public partial string Publisher { get; set; } = string.Empty;
    [ObservableProperty] public partial string Price { get; set; } = string.Empty;
    [ObservableProperty] public partial string Link { get; set; } = string.Empty;
    [ObservableProperty] public partial string? ImagePath { get; set; }
    [ObservableProperty] public partial string Description { get; set; } = string.Empty;

    public void BeginEdit(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        IsEditMode = true;
        Isbn = book.BookIsbn;
        BookTitle = book.BookTitle ?? string.Empty;
        Author = book.BookAuthor ?? string.Empty;
        Publisher = book.BookPbl ?? string.Empty;
        Price = book.BookPrice.ToString(CultureInfo.InvariantCulture);
        Link = book.BookLink ?? string.Empty;
        ImagePath = string.IsNullOrWhiteSpace(book.BookImg) ? null : book.BookImg;
        Description = book.BookExplain ?? string.Empty;
    }

    [RelayCommand]
    private void PickImage()
    {
        var path = dialogs.PickImageFile();
        if (path is not null)
        {
            ImagePath = path;
        }
    }

    [RelayCommand]
    private void Reset()
    {
        if (IsEditMode)
        {
            navigation.NavigateTo<BookSearchPageViewModel>();
            return;
        }

        Isbn = BookTitle = Author = Publisher = Price = Link = Description = string.Empty;
        ImagePath = null;
        SetStatus(string.Empty);
    }

    /// <summary>입력 오류 목록. 비어 있으면 저장 가능.</summary>
    internal List<string> Validate(out int price)
    {
        var errors = new List<string>();
        var isbnDigits = Isbn.Replace("-", "", StringComparison.Ordinal).Trim();
        if (isbnDigits.Length == 0)
        {
            errors.Add("ISBN을 입력하세요.");
        }
        else if (!isbnDigits.All(c => char.IsAsciiDigit(c) || c is 'X' or 'x') || isbnDigits.Length is not (10 or 13))
        {
            errors.Add("ISBN은 숫자 10자리 또는 13자리여야 합니다.");
        }

        if (BookTitle.Trim().Length == 0)
        {
            errors.Add("제목을 입력하세요.");
        }

        price = 0;
        if (Price.Trim().Length > 0
            && (!int.TryParse(Price.Replace(",", "", StringComparison.Ordinal).Trim(), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out price) || price < 0))
        {
            errors.Add("가격은 0 이상의 숫자로 입력하세요.");
        }

        return errors;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        var errors = Validate(out var price);
        if (errors.Count > 0)
        {
            dialogs.ShowError(string.Join(Environment.NewLine, errors));
            return;
        }

        var book = new Book
        {
            BookIsbn = Isbn.Trim(),
            BookTitle = BookTitle.Trim(),
            BookAuthor = Author.Trim(),
            BookPbl = Publisher.Trim(),
            BookPrice = price,
            BookLink = Link.Trim(),
            BookImg = ImagePath ?? string.Empty,
            BookExplain = Description.Trim(),
        };

        if (IsEditMode)
        {
            var updated = false;
            if (!await RunAsync(async () => updated = await books.UpdateAsync(book), "수정 실패"))
            {
                dialogs.ShowError(StatusMessage!);
                return;
            }

            if (!updated)
            {
                dialogs.ShowError("수정할 도서를 찾지 못했습니다.");
                return;
            }

            dialogs.ShowMessage("도서 정보를 수정했습니다.");
            navigation.NavigateTo<BookSearchPageViewModel>(p => p.Keyword = book.BookIsbn);
            return;
        }

        var created = false;
        var duplicate = false;
        var ok = await RunAsync(async () =>
        {
            duplicate = await books.GetAsync(book.BookIsbn) is not null;
            if (!duplicate)
            {
                created = await books.CreateAsync(book);
            }
        }, "등록 실패");

        if (!ok)
        {
            dialogs.ShowError(StatusMessage!);
        }
        else if (duplicate)
        {
            dialogs.ShowError("이미 등록된 ISBN입니다.");
        }
        else if (!created)
        {
            dialogs.ShowError("도서 등록 실패");
        }
        else
        {
            dialogs.ShowMessage($"'{book.BookTitle}' 도서를 등록했습니다.");
            Reset();
            SetStatus($"최근 등록: {book.BookTitle} ({book.BookIsbn})");
        }
    }
}
