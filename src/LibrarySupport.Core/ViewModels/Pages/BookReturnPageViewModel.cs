using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>도서반납 (기존 book_return): 대여 중 목록에서 골라 반납.</summary>
public sealed partial class BookReturnPageViewModel(
    IRentalRepository rentals,
    IDialogService dialogs,
    TimeProvider time) : PageViewModel("도서반납")
{
    [ObservableProperty] public partial string Keyword { get; set; } = string.Empty;

    [ObservableProperty] public partial bool OverdueOnly { get; set; }

    [ObservableProperty] public partial IReadOnlyList<RentalItem> Items { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReturnCommand))]
    public partial RentalItem? SelectedItem { get; set; }

    [ObservableProperty] public partial int TotalCount { get; private set; }
    [ObservableProperty] public partial int OverdueCount { get; private set; }

    private IReadOnlyList<RentalItem> _all = [];

    public override Task LoadAsync() => SearchAsync();

    partial void OnOverdueOnlyChanged(bool value) => ApplyFilter();

    [RelayCommand]
    private async Task SearchAsync() => await RunAsync(async () =>
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var found = await rentals.GetActiveAsync(Keyword);
        _all = [.. found.Select(r => new RentalItem(r, today)).OrderBy(r => r.DaysLeft)];
        ApplyFilter();
    }, "대여 목록을 불러오지 못했습니다");

    private void ApplyFilter()
    {
        var selected = SelectedItem?.Rental.RentalSeq;
        Items = OverdueOnly ? [.. _all.Where(r => r.IsOverdue)] : _all;
        TotalCount = _all.Count;
        OverdueCount = _all.Count(r => r.IsOverdue);
        SelectedItem = Items.FirstOrDefault(r => r.Rental.RentalSeq == selected);
        SetStatus($"대여 중 {TotalCount}건 · 연체 {OverdueCount}건");
    }

    private bool HasSelection() => SelectedItem is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task ReturnAsync()
    {
        var item = SelectedItem!;
        var r = item.Rental;
        if (!dialogs.Confirm($"{r.UserName}님의 '{r.BookTitle}'을(를) 반납 처리하시겠습니까?", "도서 반납"))
        {
            return;
        }

        var returned = false;
        if (!await RunAsync(async () => returned = await rentals.ReturnAsync(r.RentalSeq, time.GetLocalNow().Date), "반납 실패"))
        {
            dialogs.ShowError(StatusMessage!);
            return;
        }

        if (!returned)
        {
            dialogs.ShowError("이미 반납되었거나 찾을 수 없는 대여 기록입니다.");
        }
        else
        {
            dialogs.ShowMessage(item.IsOverdue
                ? $"반납 완료 ('{r.BookTitle}')\n{-item.DaysLeft}일 연체되었습니다."
                : $"반납 완료 ('{r.BookTitle}')");
        }

        SelectedItem = null;
        await SearchAsync();
    }
}
