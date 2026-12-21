using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Models;

namespace LibrarySupport.Data.Demo;

internal static class Text
{
    public static bool Has(string? value, string keyword)
        => value?.Contains(keyword, StringComparison.OrdinalIgnoreCase) == true;

    public static string? Normalize(string? keyword)
        => string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
}

public sealed class InMemoryBookRepository(InMemoryLibraryStore store) : IBookRepository
{
    public Task<bool> CreateAsync(Book book, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(book);
        lock (store.Gate)
        {
            if (store.Books.Exists(b => b.BookIsbn == book.BookIsbn))
            {
                return Task.FromResult(false);
            }

            store.Books.Add(book);
            return Task.FromResult(true);
        }
    }

    public Task<Book?> GetAsync(string isbn, CancellationToken cancellationToken = default)
    {
        lock (store.Gate) { return Task.FromResult(store.Books.Find(b => b.BookIsbn == isbn)); }
    }

    public Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken = default)
        => SearchAsync(null, cancellationToken);

    public Task<IReadOnlyList<Book>> SearchAsync(string? keyword, CancellationToken cancellationToken = default)
    {
        var kw = Text.Normalize(keyword);
        lock (store.Gate)
        {
            IReadOnlyList<Book> result = [.. store.Books
                .Where(b => kw is null || Text.Has(b.BookTitle, kw) || Text.Has(b.BookAuthor, kw)
                            || Text.Has(b.BookPbl, kw) || Text.Has(b.BookIsbn, kw))
                .OrderBy(b => b.BookTitle, StringComparer.CurrentCulture)];
            return Task.FromResult(result);
        }
    }

    public Task<bool> UpdateAsync(Book book, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(book);
        lock (store.Gate)
        {
            var index = store.Books.FindIndex(b => b.BookIsbn == book.BookIsbn);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            store.Books[index] = book;
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteAsync(string isbn, CancellationToken cancellationToken = default)
    {
        lock (store.Gate) { return Task.FromResult(store.Books.RemoveAll(b => b.BookIsbn == isbn) > 0); }
    }
}

public sealed class InMemoryUserRepository(InMemoryLibraryStore store) : IUserRepository
{
    public Task<bool> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        lock (store.Gate)
        {
            if (store.Users.Exists(u => u.UserPhone == user.UserPhone))
            {
                return Task.FromResult(false);
            }

            store.Users.Add(user);
            return Task.FromResult(true);
        }
    }

    public Task<User?> GetAsync(string userPhone, CancellationToken cancellationToken = default)
    {
        lock (store.Gate) { return Task.FromResult(store.Users.Find(u => u.UserPhone == userPhone)); }
    }

    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
        => SearchAsync(null, cancellationToken);

    public Task<IReadOnlyList<User>> SearchAsync(string? keyword, CancellationToken cancellationToken = default)
    {
        var kw = Text.Normalize(keyword);
        lock (store.Gate)
        {
            IReadOnlyList<User> result = [.. store.Users
                .Where(u => kw is null || Text.Has(u.UserName, kw) || Text.Has(u.UserPhone, kw) || Text.Has(u.UserMail, kw))
                .OrderBy(u => u.UserName, StringComparer.CurrentCulture)];
            return Task.FromResult(result);
        }
    }

    public Task<bool> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        lock (store.Gate)
        {
            var index = store.Users.FindIndex(u => u.UserPhone == user.UserPhone);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            store.Users[index] = user;
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteAsync(string userPhone, CancellationToken cancellationToken = default)
    {
        lock (store.Gate) { return Task.FromResult(store.Users.RemoveAll(u => u.UserPhone == userPhone) > 0); }
    }
}

public sealed class InMemoryRentalRepository(InMemoryLibraryStore store) : IRentalRepository
{
    public Task<bool> CreateAsync(Rental rental, CancellationToken cancellationToken = default)
    {
        store.Add(rental);
        return Task.FromResult(true);
    }

    public Task<bool> RentAsync(string isbn, string userPhone, DateTime rentalDate, DateTime dueDate,
        CancellationToken cancellationToken = default)
    {
        lock (store.Gate)
        {
            if (store.Rentals.Exists(r => r.BookIsbn == isbn && r.RentalStatus == RentalStatus.Rented))
            {
                return Task.FromResult(false);
            }

            store.Rentals.Add(new Rental
            {
                RentalSeq = store.Rentals.Count == 0 ? 1 : store.Rentals.Max(r => r.RentalSeq) + 1,
                BookIsbn = isbn,
                UserPhone = userPhone,
                RentalStatus = RentalStatus.Rented,
                RentalDate = rentalDate,
                RentalReturnDate = dueDate,
            });
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<RentalDetail>> GetActiveAsync(string? keyword = null,
        CancellationToken cancellationToken = default)
    {
        var kw = Text.Normalize(keyword);
        lock (store.Gate)
        {
            IReadOnlyList<RentalDetail> result = [.. ActiveDetails()
                .Where(r => kw is null || Text.Has(r.UserName, kw) || Text.Has(r.UserPhone, kw)
                            || Text.Has(r.BookTitle, kw) || Text.Has(r.BookIsbn, kw))];
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<RentalDetail>> GetActiveByUserAsync(string userPhone,
        CancellationToken cancellationToken = default)
    {
        lock (store.Gate)
        {
            IReadOnlyList<RentalDetail> result = [.. ActiveDetails().Where(r => r.UserPhone == userPhone)];
            return Task.FromResult(result);
        }
    }

    public Task<bool> ReturnAsync(int rentalSeq, DateTime returnDate, CancellationToken cancellationToken = default)
    {
        lock (store.Gate)
        {
            var index = store.Rentals.FindIndex(r => r.RentalSeq == rentalSeq && r.RentalStatus == RentalStatus.Rented);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            var r = store.Rentals[index];
            store.Rentals[index] = new Rental
            {
                RentalSeq = r.RentalSeq,
                BookIsbn = r.BookIsbn,
                UserPhone = r.UserPhone,
                RentalStatus = RentalStatus.Returned,
                RentalDate = r.RentalDate,
                RentalReturnDate = returnDate,
            };
            return Task.FromResult(true);
        }
    }

    // 호출하는 쪽에서 Gate를 잡고 있어야 합니다.
    private List<RentalDetail> ActiveDetails()
        => store.Rentals
            .Where(r => r.RentalStatus == RentalStatus.Rented)
            .OrderBy(r => r.RentalReturnDate)
            .Select(r => new RentalDetail
            {
                RentalSeq = r.RentalSeq,
                BookIsbn = r.BookIsbn,
                BookTitle = store.Books.Find(b => b.BookIsbn == r.BookIsbn)?.BookTitle,
                UserPhone = r.UserPhone,
                UserName = store.Users.Find(u => u.UserPhone == r.UserPhone)?.UserName,
                RentalStatus = r.RentalStatus,
                RentalDate = r.RentalDate,
                RentalReturnDate = r.RentalReturnDate,
            })
            .ToList();
}
