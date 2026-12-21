using LibrarySupport.Core.Models;

namespace LibrarySupport.Core.Abstractions;

/// <summary>창 열기/앱 종료처럼 셸 수준 동작을 담당.</summary>
public interface IWindowService
{
    /// <summary>회원등록 창을 모달로 띄웁니다. 수정할 회원을 주면 수정 모드. 저장했으면 true.</summary>
    bool ShowUserRegistrationDialog(User? userToEdit = null);

    /// <summary>기본 브라우저로 링크를 엽니다.</summary>
    void OpenLink(string url);

    void ExitApplication();
}
