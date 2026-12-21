using LibrarySupport.Core.Models;

namespace LibrarySupport.Core.Abstractions;

public interface IBookRepository
{
    Task<bool> CreateAsync(Book book, CancellationToken cancellationToken = default);
    Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default);
    /// <summary>제목·저자·출판사·ISBN 부분 일치 검색. 키워드가 비면 전체.</summary>
    Task<IReadOnlyList<Book>> SearchAsync(string? keyword, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string isbn, CancellationToken cancellationToken = default);
}

public interface IUserRepository
{
    Task<bool> CreateAsync(User user, CancellationToken cancellationToken = default);
    Task<User?> GetAsync(string userPhone, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    /// <summary>이름·전화번호·이메일 부분 일치 검색. 키워드가 비면 전체.</summary>
    Task<IReadOnlyList<User>> SearchAsync(string? keyword, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(User user, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string userPhone, CancellationToken cancellationToken = default);
}

public interface IRentalRepository
{
    /// <summary>대여 기록을 그대로 넣습니다 (기존 RentalRepository.Create).</summary>
    Task<bool> CreateAsync(Rental rental, CancellationToken cancellationToken = default);

    /// <summary>
    /// 새 일련번호로 대여를 등록합니다. 그 도서가 이미 대여 중이면 등록하지 않고 false.
    /// </summary>
    Task<bool> RentAsync(string isbn, string userPhone, DateTime rentalDate, DateTime dueDate,
        CancellationToken cancellationToken = default);

    /// <summary>대여 중인 기록. 키워드는 회원 이름·전화번호, 도서 제목·ISBN 부분 일치.</summary>
    Task<IReadOnlyList<RentalDetail>> GetActiveAsync(string? keyword = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RentalDetail>> GetActiveByUserAsync(string userPhone,
        CancellationToken cancellationToken = default);

    /// <summary>반납 처리: 상태를 반납으로 바꾸고 반납일을 기록합니다.</summary>
    Task<bool> ReturnAsync(int rentalSeq, DateTime returnDate, CancellationToken cancellationToken = default);
}
