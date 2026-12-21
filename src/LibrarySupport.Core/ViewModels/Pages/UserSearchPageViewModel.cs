using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>회원조회 (기존 user_check).</summary>
public sealed partial class UserSearchPageViewModel(
    IUserRepository users,
    IRentalRepository rentals,
    IDialogService dialogs,
    IWindowService windows,
    TimeProvider time) : PageViewModel("회원조회")
{
    [ObservableProperty]
    public partial string Keyword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<UserItem> Items { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(ToggleWithdrawalCommand), nameof(DeleteCommand))]
    [NotifyPropertyChangedFor(nameof(WithdrawalText))]
    public partial UserItem? SelectedItem { get; set; }

    /// <summary>선택한 회원이 대여 중인 도서.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<RentalItem> SelectedRentals { get; private set; } = [];

    public string WithdrawalText => SelectedItem is { IsActive: false } ? "탈퇴 취소" : "탈퇴 처리";

    private IReadOnlyList<RentalDetail> _activeRentals = [];

    public override Task LoadAsync() => SearchAsync();

    [RelayCommand]
    private async Task SearchAsync() => await RunAsync(async () =>
    {
        var selectedPhone = SelectedItem?.User.UserPhone;
        var found = await users.SearchAsync(Keyword);
        _activeRentals = await rentals.GetActiveAsync();
        var counts = _activeRentals.GroupBy(r => r.UserPhone).ToDictionary(g => g.Key, g => g.Count());
        Items = [.. found.Select(u => new UserItem(u, counts.GetValueOrDefault(u.UserPhone)))];
        SelectedItem = Items.FirstOrDefault(i => i.User.UserPhone == selectedPhone) ?? (Items.Count > 0 ? Items[0] : null);
        SetStatus(Keyword.Length == 0 ? $"전체 {Items.Count}명" : $"'{Keyword}' 검색 결과 {Items.Count}명");
    }, "회원을 불러오지 못했습니다");

    partial void OnSelectedItemChanged(UserItem? value)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        SelectedRentals = value is null
            ? []
            : [.. _activeRentals.Where(r => r.UserPhone == value.User.UserPhone)
                .OrderBy(r => r.RentalReturnDate)
                .Select(r => new RentalItem(r, today))];
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (windows.ShowUserRegistrationDialog())
        {
            await SearchAsync();
        }
    }

    private bool HasSelection() => SelectedItem is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task EditAsync()
    {
        if (windows.ShowUserRegistrationDialog(SelectedItem!.User))
        {
            await SearchAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task ToggleWithdrawalAsync()
    {
        var item = SelectedItem!;
        if (item.IsActive && item.ActiveRentalCount > 0)
        {
            dialogs.ShowMessage($"대여 중인 도서가 {item.ActiveRentalCount}권 있어 탈퇴 처리할 수 없습니다.");
            return;
        }

        var action = item.IsActive ? "탈퇴 처리" : "탈퇴 취소";
        if (!dialogs.Confirm($"{item.User.UserName} 회원을 {action}하시겠습니까?", action))
        {
            return;
        }

        var updated = new User
        {
            UserPhone = item.User.UserPhone,
            UserName = item.User.UserName,
            UserBirthdate = item.User.UserBirthdate,
            UserGender = item.User.UserGender,
            UserMail = item.User.UserMail,
            UserImage = item.User.UserImage,
            UserWithDr = item.IsActive ? UserStatus.Withdrawn : UserStatus.Active,
        };

        if (await RunAsync(() => users.UpdateAsync(updated), $"{action} 실패"))
        {
            await SearchAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        var item = SelectedItem!;
        if (item.ActiveRentalCount > 0)
        {
            dialogs.ShowMessage($"대여 중인 도서가 {item.ActiveRentalCount}권 있어 삭제할 수 없습니다.");
            return;
        }

        if (!dialogs.Confirm($"{item.User.UserName} ({item.User.UserPhone}) 회원을 삭제하시겠습니까?\n삭제하면 되돌릴 수 없습니다.", "회원 삭제"))
        {
            return;
        }

        if (await RunAsync(() => users.DeleteAsync(item.User.UserPhone), "삭제 실패"))
        {
            SelectedItem = null;
            await SearchAsync();
        }
    }
}
