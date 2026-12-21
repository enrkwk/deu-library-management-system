using LibrarySupport.Core.ViewModels.Pages;

namespace LibrarySupport.Core.Abstractions;

/// <summary>메인 창 가운데 영역의 페이지 전환.</summary>
public interface INavigationService
{
    PageViewModel? CurrentPage { get; }

    event EventHandler? Navigated;

    /// <summary>새 페이지를 만들어 표시합니다. configure는 로드 전에 호출됩니다.</summary>
    TPage NavigateTo<TPage>(Action<TPage>? configure = null) where TPage : PageViewModel;
}

/// <summary>페이지 뷰모델 생성 (앱에서 DI 컨테이너로 구현).</summary>
public interface IPageFactory
{
    TPage Create<TPage>() where TPage : PageViewModel;
}

/// <summary>현재 데이터 원본 (상단 바 표시용).</summary>
public sealed record DataSourceInfo(string Name, bool IsDemo);
