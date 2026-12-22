using System.Globalization;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Core.ViewModels;

/// <summary>도서 목록 한 줄.</summary>
public sealed record BookItem(Book Book, bool IsRented)
{
    public string StatusText => IsRented ? "대여중" : "대여가능";
    public string PriceText => Book.BookPrice.ToString("N0", CultureInfo.GetCultureInfo("ko-KR")) + "원";
}

/// <summary>회원 목록 한 줄.</summary>
public sealed record UserItem(User User, int ActiveRentalCount)
{
    public string GenderText => Gender.ToText(User.UserGender);
    public bool IsActive => User.UserWithDr == UserStatus.Active;
    public string StatusText => IsActive ? "정상" : "탈퇴";
}

/// <summary>대여 목록 한 줄. 기준일(today)로 연체 여부를 계산합니다.</summary>
public sealed record RentalItem(RentalDetail Rental, DateOnly Today)
{
    public DateOnly DueDate => DateOnly.FromDateTime(Rental.RentalReturnDate);
    public int DaysLeft => DueDate.DayNumber - Today.DayNumber;
    public bool IsOverdue => DaysLeft < 0;

    /// <summary>반납 기한이 3일 이내로 남았지만 아직 연체는 아닌 대여.</summary>
    public bool IsDueSoon => DaysLeft is >= 0 and <= DueSoonDays;

    public const int DueSoonDays = 3;
    public string DueText => IsOverdue ? $"연체 {-DaysLeft}일" : DaysLeft == 0 ? "오늘 반납" : $"D-{DaysLeft}";
}

/// <summary>홈 서가의 책 한 권. 대여 중이면 빈자리로 보입니다.</summary>
public sealed record ShelfItem(Book Book, RentalItem? Rental)
{
    public bool IsOut => Rental is not null;
    public bool IsOverdue => Rental?.IsOverdue == true;
    public string Description => Rental is null
        ? $"{Book.BookTitle} · {Book.BookAuthor}"
        : $"{Book.BookTitle} · {Rental.Rental.UserName} 대여 중 ({Rental.DueText})";
}
