namespace LibrarySupport.Core.Abstractions;

/// <summary>뷰모델이 UI 프레임워크에 의존하지 않고 대화상자를 띄우기 위한 추상화.</summary>
public interface IDialogService
{
    /// <summary>예/아니요 확인 대화상자. 예를 누르면 true.</summary>
    bool Confirm(string message, string title);

    void ShowMessage(string message);

    void ShowError(string message);

    /// <summary>이미지 파일 선택. 취소하면 null.</summary>
    string? PickImageFile();
}
