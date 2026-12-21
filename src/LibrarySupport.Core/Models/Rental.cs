namespace LibrarySupport.Core.Models;

/// <summary>대여 기록 (Rentals 테이블).</summary>
public sealed class Rental
{
    public int RentalSeq { get; init; }
    public required string BookIsbn { get; init; }
    public required string UserPhone { get; init; }
    /// <summary><see cref="RentalStatus"/> 참고.</summary>
    public int RentalStatus { get; init; }
    public DateTime RentalDate { get; init; }
    /// <summary>대여 중에는 반납 예정일, 반납 후에는 실제 반납일.</summary>
    public DateTime RentalReturnDate { get; init; }
}

/// <summary>대여 목록 화면용: 대여 기록 + 도서 제목 + 회원 이름.</summary>
public sealed class RentalDetail
{
    public int RentalSeq { get; init; }
    public required string BookIsbn { get; init; }
    public string? BookTitle { get; init; }
    public required string UserPhone { get; init; }
    public string? UserName { get; init; }
    public int RentalStatus { get; init; }
    public DateTime RentalDate { get; init; }
    public DateTime RentalReturnDate { get; init; }
}

public static class RentalStatus
{
    public const int Rented = 0;
    public const int Returned = 1;
}
