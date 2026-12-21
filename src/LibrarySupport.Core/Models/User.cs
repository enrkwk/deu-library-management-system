namespace LibrarySupport.Core.Models;

/// <summary>회원 (Users 테이블). 전화번호가 기본 키입니다.</summary>
public sealed class User
{
    public required string UserPhone { get; init; }
    public string? UserName { get; init; }
    public string? UserBirthdate { get; init; }
    /// <summary><see cref="Gender"/> 참고 (기존 콤보박스 인덱스와 동일).</summary>
    public int UserGender { get; init; }
    public string? UserMail { get; init; }
    /// <summary>프로필 이미지 파일 경로.</summary>
    public string? UserImage { get; init; }
    /// <summary><see cref="UserStatus"/> 참고. 기존 기본값 1을 유지합니다.</summary>
    public int UserWithDr { get; init; } = UserStatus.Active;
}

public static class UserStatus
{
    public const int Withdrawn = 0;
    public const int Active = 1;
}

public static class Gender
{
    public const int None = 0;
    public const int Male = 1;
    public const int Female = 2;

    public static string ToText(int value) => value switch
    {
        Male => "남",
        Female => "여",
        _ => "-",
    };
}
