using LibrarySupport.Core.Models;
using LibrarySupport.Core.ViewModels;

namespace LibrarySupport.Tests;

public class UserRegistrationViewModelTests
{
    private readonly TestEnvironment _env = new(seed: false);
    private readonly UserRegistrationViewModel _vm;
    private int _closeCount;

    public UserRegistrationViewModelTests()
    {
        _vm = new UserRegistrationViewModel(_env.Users, _env.Dialogs);
        _vm.CloseRequested += (_, _) => _closeCount++;
    }

    private void FillValid()
    {
        _vm.Phone = " 010-1234-5678 ";
        _vm.Name = " 홍길동 ";
        _vm.Birthdate = "2000-01-01";
        _vm.GenderIndex = Gender.Female;
        _vm.Email = "hong@example.com ";
        _vm.ImagePath = @"C:\pic.png";
    }

    [Fact]
    public async Task Save_creates_trimmed_user_shows_success_and_closes()
    {
        FillValid();

        await _vm.SaveCommand.ExecuteAsync(null);

        var saved = Assert.Single(await _env.Users.GetAllAsync());
        Assert.Equal("010-1234-5678", saved.UserPhone);
        Assert.Equal("홍길동", saved.UserName);
        Assert.Equal("2000-01-01", saved.UserBirthdate);
        Assert.Equal(Gender.Female, saved.UserGender);
        Assert.Equal("hong@example.com", saved.UserMail);
        Assert.Equal(@"C:\pic.png", saved.UserImage);
        Assert.Equal(UserStatus.Active, saved.UserWithDr);
        Assert.Equal(["회원 등록 성공"], _env.Dialogs.Messages);
        Assert.True(_vm.Saved);
        Assert.Equal(1, _closeCount);
    }

    [Fact]
    public async Task Save_rejects_duplicate_phone_and_stays_open()
    {
        await _env.Users.CreateAsync(new User { UserPhone = "010-1234-5678", UserName = "기존" });
        FillValid();

        await _vm.SaveCommand.ExecuteAsync(null);

        var error = Assert.Single(_env.Dialogs.Errors);
        Assert.Contains("이미 등록된 전화번호", error, StringComparison.Ordinal);
        Assert.Equal(0, _closeCount);
        Assert.False(_vm.Saved);
    }

    [Theory]
    [InlineData("", "홍길동", "", "", "전화번호를 입력하세요.")]
    [InlineData("02-123", "홍길동", "", "", "전화번호 형식")]
    [InlineData("01012345678", "", "", "", "이름을 입력하세요.")]
    [InlineData("01012345678", "홍길동", "2000/1/1", "", "생년월일")]
    [InlineData("01012345678", "홍길동", "", "not-mail", "이메일 형식")]
    public async Task Save_validates_input(string phone, string name, string birth, string mail, string expected)
    {
        _vm.Phone = phone;
        _vm.Name = name;
        _vm.Birthdate = birth;
        _vm.Email = mail;

        await _vm.SaveCommand.ExecuteAsync(null);

        Assert.Contains(expected, Assert.Single(_env.Dialogs.Errors), StringComparison.Ordinal);
        Assert.Empty(await _env.Users.GetAllAsync());
        Assert.Equal(0, _closeCount);
    }

    [Fact]
    public async Task Save_database_error_shows_failure_with_reason()
    {
        var vm = new UserRegistrationViewModel(
            new ThrowingUserRepository(new InvalidOperationException("DB 연결 실패")), _env.Dialogs);
        vm.Phone = "010-1111-2222";
        vm.Name = "홍길동";

        await vm.SaveCommand.ExecuteAsync(null);

        var message = Assert.Single(_env.Dialogs.Errors);
        Assert.StartsWith("회원 등록 실패", message, StringComparison.Ordinal);
        Assert.Contains("DB 연결 실패", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Edit_mode_updates_existing_user_and_keeps_withdrawal_status()
    {
        var original = new User
        {
            UserPhone = "010-2222-3333", UserName = "이전", UserGender = Gender.Male, UserWithDr = UserStatus.Withdrawn,
        };
        await _env.Users.CreateAsync(original);

        _vm.BeginEdit(original);
        Assert.True(_vm.IsEditMode);
        Assert.Equal("회원 수정", _vm.Heading);
        _vm.Name = "변경";

        await _vm.SaveCommand.ExecuteAsync(null);

        var saved = await _env.Users.GetAsync("010-2222-3333");
        Assert.Equal("변경", saved!.UserName);
        Assert.Equal(UserStatus.Withdrawn, saved.UserWithDr);
        Assert.Equal(["회원 정보 수정 완료"], _env.Dialogs.Messages);
        Assert.Equal(1, _closeCount);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void Cancel_asks_for_confirmation(bool answer, int expectedCloses)
    {
        _env.Dialogs.ConfirmResult = answer;

        _vm.CancelCommand.Execute(null);

        Assert.Equal([("정말로 가입을 중단하시겠습니까?", "가입 중단 확인")], _env.Dialogs.Confirms);
        Assert.Equal(expectedCloses, _closeCount);
    }

    [Fact]
    public void Pick_image_sets_path_and_cancel_keeps_previous()
    {
        _env.Dialogs.ImageToPick = @"C:\a.png";
        _vm.PickImageCommand.Execute(null);
        Assert.Equal(@"C:\a.png", _vm.ImagePath);

        _env.Dialogs.ImageToPick = null;
        _vm.PickImageCommand.Execute(null);
        Assert.Equal(@"C:\a.png", _vm.ImagePath);
    }

    [Theory]
    [InlineData("", "전화번호를 입력하세요.")]
    [InlineData("010-0000-0000", "이미 등록된 전화번호입니다.")]
    [InlineData("010-9999-9999", "사용 가능한 전화번호입니다.")]
    public async Task Duplicate_check_reports_phone_availability(string phone, string expected)
    {
        await _env.Users.CreateAsync(new User { UserPhone = "010-0000-0000" });
        _vm.Phone = phone;

        await _vm.CheckDuplicateCommand.ExecuteAsync(null);

        Assert.Equal([expected], _env.Dialogs.Messages);
    }

    [Fact]
    public void Gender_options_match_original_combo()
        => Assert.Equal(["", "남", "여"], _vm.GenderOptions);
}
