using LibrarySupport.Core.Models;

namespace LibrarySupport.Data.Demo;

/// <summary>DB 없이 화면을 시연·테스트하기 위한 메모리 저장소. 세 리포지토리가 함께 씁니다.</summary>
public sealed class InMemoryLibraryStore
{
    internal Lock Gate { get; } = new();
    internal List<Book> Books { get; } = [];
    internal List<User> Users { get; } = [];
    internal List<Rental> Rentals { get; } = [];

    public void Add(Book book)
    {
        lock (Gate) { Books.Add(book); }
    }

    public void Add(User user)
    {
        lock (Gate) { Users.Add(user); }
    }

    public void Add(Rental rental)
    {
        lock (Gate) { Rentals.Add(rental); }
    }
}
