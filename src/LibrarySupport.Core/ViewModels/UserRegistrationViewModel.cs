using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Core.ViewModels;

/// <summary>회원등록 팝업 (기존 User_Res + UserResPresenter). 회원조회에서 열면 수정 모드.</summary>
public sealed partial class UserRegistrationViewModel(
    IUserRepository userRepository,
    IDialogService dialogService) : ObservableObject
{
    internal const string CancelConfirmMessage = "정말로 가입을 중단하시겠습니까?";
    internal const string CancelConfirmTitle = "가입 중단 확인";
    internal const string EditCancelConfirmMessage = "정말로 수정을 취소하시겠습니까?";
    internal const string EditCancelConfirmTitle = "수정 취소 확인";
    internal const string SaveSucceededMessage = "회원 등록 성공";
    internal const string SaveFailedMessage = "회원 등록 실패";
    internal const string UpdateSucceededMessage = "회원 정보 수정 완료";
    internal const string UpdateFailedMessage = "회원 정보 수정 실패";

    /// <summary>성별 콤보박스 항목. 선택한 인덱스가 그대로 User_Gender 값이 됩니다.</summary>
    public IReadOnlyList<string> GenderOptions { get; } = ["", "남", "여"];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial bool IsEditMode { get; private set; }

    public string Heading => IsEditMode ? "회원 수정" : "회원 등록";

    [ObservableProperty] public partial string Phone { get; set; } = string.Empty;
    [ObservableProperty] public partial string Name { get; set; } = string.Empty;
    [ObservableProperty] public partial string Birthdate { get; set; } = string.Empty;
    [ObservableProperty] public partial int GenderIndex { get; set; }
    [ObservableProperty] public partial string Email { get; set; } = string.Empty;
    [ObservableProperty] public partial string? ImagePath { get; set; }

    /// <summary>저장에 성공했는지 (창을 연 쪽에서 목록을 새로 고칠 때 사용).</summary>
    public bool Saved { get; private set; }

    private int _withdrawalStatus = UserStatus.Active;

    /// <summary>뷰가 창을 닫아야 할 때 발생합니다.</summary>
    public event EventHandler? CloseRequested;

    public void BeginEdit(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        IsEditMode = true;
        Phone = user.UserPhone;
        Name = user.UserName ?? string.Empty;
        Birthdate = user.UserBirthdate ?? string.Empty;
        GenderIndex = user.UserGender is >= Gender.None and <= Gender.Female ? user.UserGender : Gender.None;
        Email = user.UserMail ?? string.Empty;
        ImagePath = string.IsNullOrWhiteSpace(user.UserImage) ? null : user.UserImage;
        _withdrawalStatus = user.UserWithDr;
    }

    [GeneratedRegex(@"^01[016789]-?\d{3,4}-?\d{4}$")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();

    /// <summary>입력 오류 목록. 비어 있으면 저장 가능.</summary>
    internal List<string> Validate()
    {
        var errors = new List<string>();
        var phone = Phone.Trim();
        if (phone.Length == 0)
        {
            errors.Add("전화번호를 입력하세요.");
        }
        else if (!PhonePattern().IsMatch(phone))
        {
            errors.Add("전화번호 형식이 올바르지 않습니다. (예: 010-1234-5678)");
        }

        if (Name.Trim().Length == 0)
        {
            errors.Add("이름을 입력하세요.");
        }

        var birth = Birthdate.Trim();
        if (birth.Length > 0 && !DateOnly.TryParseExact(birth, ["yyyy-MM-dd", "yyyyMMdd"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            errors.Add("생년월일은 yyyy-MM-dd 형식으로 입력하세요. (예: 2001-03-15)");
        }

        var mail = Email.Trim();
        if (mail.Length > 0 && !EmailPattern().IsMatch(mail))
        {
            errors.Add("이메일 형식이 올바르지 않습니다.");
        }

        return errors;
    }

    [RelayCommand]
    private void PickImage()
    {
        var path = dialogService.PickImageFile();
        if (path is not null)
        {
            ImagePath = path;
        }
    }

    [RelayCommand]
    private async Task CheckDuplicateAsync(CancellationToken cancellationToken)
    {
        var phone = Phone.Trim();
        if (phone.Length == 0)
        {
            dialogService.ShowMessage("전화번호를 입력하세요.");
            return;
        }

        try
        {
            var existing = await userRepository.GetAsync(phone, cancellationToken);
            dialogService.ShowMessage(existing is null
                ? "사용 가능한 전화번호입니다."
                : "이미 등록된 전화번호입니다.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            dialogService.ShowError($"중복확인 실패\n{ex.Message}");
        }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var errors = Validate();
        if (errors.Count > 0)
        {
            dialogService.ShowError(string.Join(Environment.NewLine, errors));
            return;
        }

        var user = new User
        {
            UserPhone = Phone.Trim(),
            UserName = Name.Trim(),
            UserBirthdate = Birthdate.Trim(),
            UserGender = GenderIndex,
            UserMail = Email.Trim(),
            UserImage = ImagePath ?? string.Empty,
            UserWithDr = _withdrawalStatus,
        };

        var failed = IsEditMode ? UpdateFailedMessage : SaveFailedMessage;
        bool ok;
        try
        {
            if (IsEditMode)
            {
                ok = await userRepository.UpdateAsync(user, cancellationToken);
            }
            else if (await userRepository.GetAsync(user.UserPhone, cancellationToken) is not null)
            {
                dialogService.ShowError($"{failed}\n이미 등록된 전화번호입니다.");
                return;
            }
            else
            {
                ok = await userRepository.CreateAsync(user, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            dialogService.ShowError($"{failed}\n{ex.Message}");
            return;
        }

        if (ok)
        {
            Saved = true;
            dialogService.ShowMessage(IsEditMode ? UpdateSucceededMessage : SaveSucceededMessage);
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            dialogService.ShowError(failed);
        }
    }

    /// <summary>취소 버튼과 우측 상단 종료 버튼이 함께 씁니다.</summary>
    [RelayCommand]
    private void Cancel()
    {
        var confirmed = IsEditMode
            ? dialogService.Confirm(EditCancelConfirmMessage, EditCancelConfirmTitle)
            : dialogService.Confirm(CancelConfirmMessage, CancelConfirmTitle);
        if (confirmed)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
