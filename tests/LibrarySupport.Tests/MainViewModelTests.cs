using LibrarySupport.Core.ViewModels.Pages;

namespace LibrarySupport.Tests;

public class MainViewModelTests
{
    private readonly TestEnvironment _env = new();

    [Fact]
    public void Starts_on_home_with_all_menus_expanded()
    {
        var vm = _env.CreateMain();

        Assert.IsType<HomePageViewModel>(vm.CurrentPage);
        Assert.Equal("홈", vm.CurrentMenuTitle);
        Assert.True(vm.IsBookMenuExpanded);
        Assert.True(vm.IsUserMenuExpanded);
        Assert.True(vm.IsRentalMenuExpanded);
        Assert.True(vm.DataSource.IsDemo);
    }

    [Fact]
    public void Menu_commands_navigate_and_update_title()
    {
        var vm = _env.CreateMain();
        (Action Open, Type Page, string Title)[] cases =
        [
            (() => vm.OpenBookSearchCommand.Execute(null), typeof(BookSearchPageViewModel), "도서조회"),
            (() => vm.OpenBookRegisterCommand.Execute(null), typeof(BookRegisterPageViewModel), "도서등록"),
            (() => vm.OpenUserSearchCommand.Execute(null), typeof(UserSearchPageViewModel), "회원조회"),
            (() => vm.OpenBookRentalCommand.Execute(null), typeof(BookRentalPageViewModel), "도서대여"),
            (() => vm.OpenBookReturnCommand.Execute(null), typeof(BookReturnPageViewModel), "도서반납"),
            (() => vm.GoHomeCommand.Execute(null), typeof(HomePageViewModel), "홈"),
        ];

        foreach (var (open, page, title) in cases)
        {
            open();
            Assert.IsType(page, vm.CurrentPage);
            Assert.Equal(title, vm.CurrentMenuTitle);
        }
    }

    [Fact]
    public void Toggle_commands_collapse_and_expand_each_group()
    {
        var vm = _env.CreateMain();
        vm.ToggleBookMenuCommand.Execute(null);
        vm.ToggleUserMenuCommand.Execute(null);
        vm.ToggleRentalMenuCommand.Execute(null);
        Assert.False(vm.IsBookMenuExpanded);
        Assert.False(vm.IsUserMenuExpanded);
        Assert.False(vm.IsRentalMenuExpanded);

        vm.ToggleBookMenuCommand.Execute(null);
        Assert.True(vm.IsBookMenuExpanded);
    }

    [Fact]
    public void User_register_opens_dialog_and_sets_title_without_changing_page()
    {
        var vm = _env.CreateMain();
        vm.OpenBookSearchCommand.Execute(null);
        var raised = new List<string?>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        vm.OpenUserRegisterCommand.Execute(null);

        Assert.Single(_env.Windows.RegistrationDialogs);
        Assert.Equal("회원등록", vm.CurrentMenuTitle);
        Assert.IsType<BookSearchPageViewModel>(vm.CurrentPage);
        Assert.Contains(nameof(vm.CurrentMenuTitle), raised);

        vm.GoHomeCommand.Execute(null);
        Assert.Equal("홈", vm.CurrentMenuTitle);
    }

    [Fact]
    public void Page_navigation_from_inside_a_page_updates_main_window()
    {
        var vm = _env.CreateMain();
        var home = Assert.IsType<HomePageViewModel>(vm.CurrentPage);

        home.SearchText = "  데이터베이스 ";
        home.SearchCommand.Execute(null);

        var search = Assert.IsType<BookSearchPageViewModel>(vm.CurrentPage);
        Assert.Equal("데이터베이스", search.Keyword);
        Assert.Equal("도서조회", vm.CurrentMenuTitle);
    }

    [Fact]
    public void Exit_command_exits_application()
    {
        _env.CreateMain().ExitCommand.Execute(null);
        Assert.True(_env.Windows.ExitCalled);
    }
}
