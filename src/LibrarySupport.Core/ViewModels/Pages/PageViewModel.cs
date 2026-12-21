using CommunityToolkit.Mvvm.ComponentModel;

namespace LibrarySupport.Core.ViewModels.Pages;

/// <summary>메인 화면 가운데 영역에 표시되는 페이지의 기반 클래스.</summary>
public abstract partial class PageViewModel(string title) : ObservableObject
{
    /// <summary>상단 바와 "현재메뉴" 박스에 표시할 메뉴 이름.</summary>
    public string Title { get; } = title;

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    /// <summary>페이지 아래 상태 줄 문구.</summary>
    [ObservableProperty]
    public partial string? StatusMessage { get; protected set; }

    [ObservableProperty]
    public partial bool IsError { get; private set; }

    /// <summary>탐색 직후 시작된 로드 작업 (테스트에서 기다릴 때 사용).</summary>
    public Task LoadTask { get; internal set; } = Task.CompletedTask;

    /// <summary>페이지가 표시될 때 한 번 호출됩니다.</summary>
    public virtual Task LoadAsync() => Task.CompletedTask;

    protected void SetStatus(string message)
    {
        IsError = false;
        StatusMessage = message;
    }

    protected void SetError(string message)
    {
        IsError = true;
        StatusMessage = message;
    }

    /// <summary>작업 중 표시를 켜고, 예외는 상태 줄 오류로 바꿉니다. 성공하면 true.</summary>
    protected async Task<bool> RunAsync(Func<Task> action, string failureMessage)
    {
        ArgumentNullException.ThrowIfNull(action);
        IsBusy = true;
        try
        {
            await action();
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            SetError($"{failureMessage}: {ex.Message}");
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
