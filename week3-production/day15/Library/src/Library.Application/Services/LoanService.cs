using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Options;
using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Library.Application.Services;

// Borrow and return: business rules + writes on TWO tables.
// It uses ILibraryDbContext: the work spans several tables and needs a transaction,
// which the generic IRepository<T> (one table at a time) can't express.
// Day 11: ILibraryDbContext (Application) instead of LibraryDbContext (Infrastructure).
public class LoanService : ILoanService
{
    private readonly ILibraryDbContext _db;
    private readonly TimeProvider _timeProvider;
    private readonly LibraryOptions _options;
    private readonly ILogger<LoanService> _logger;
    private readonly HybridCache _cache;   // Day 14 Step 4: borrow/return change Book.IsAvailable

    public LoanService(
        ILibraryDbContext db,
        TimeProvider timeProvider,
        IOptions<LibraryOptions> options,
        ILogger<LoanService> logger,
        HybridCache cache)
    {
        _db = db;
        _timeProvider = timeProvider;
        _options = options.Value;
        _logger = logger;
        _cache = cache;
    }

    // ── RETURN: one SaveChanges = one transaction (EF does it for you) ─────────────
    public async Task<ReturnStatus> ReturnAsync(int loanId, CancellationToken cancellationToken = default)
    {
        // Include: here we WANT tracked entities, because we are going to CHANGE them.
        Loan? loan = await _db.Loans
            .Include(l => l.Book)
            .FirstOrDefaultAsync(l => l.Id == loanId, cancellationToken);

        if (loan is null)
        {
            return ReturnStatus.LoanNotFound;
        }

        if (loan.ReturnedAt is not null)
        {
            return ReturnStatus.AlreadyReturned;
        }

        // Two changes, in memory only (no SQL yet)...
        loan.ReturnedAt = _timeProvider.GetUtcNow().UtcDateTime;   // Loans row
        loan.Book.IsAvailable = true;                              // Books row

        // ...saved by ONE SaveChanges. EF wraps both UPDATEs in a transaction automatically:
        // both are saved, or (if one fails) neither is.
        await _db.SaveChangesAsync(cancellationToken);
        await _cache.RemoveAsync(CacheKeys.Book(loan.BookId), cancellationToken);   // IsAvailable changed

        _logger.LogInformation("Loan {LoanId} returned: book {BookId} is available again", loanId, loan.BookId);
        return ReturnStatus.Returned;
    }

    // ── BORROW: an EXPLICIT transaction (several separate SQL commands) ─────────────
    public async Task<BorrowResult> BorrowAsync(int bookId, int memberId, CancellationToken cancellationToken = default)
    {
        if (!await _db.Members.AnyAsync(m => m.Id == memberId, cancellationToken))
        {
            return new BorrowResult(BorrowStatus.MemberNotFound);
        }

        // BEGIN TRANSACTION. "await using": if we leave this method WITHOUT calling CommitAsync
        // (an early return or an exception), the transaction is ROLLED BACK automatically.
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // 1) Claim the book: "mark it NOT available, but ONLY IF it is available right now".
        //    ExecuteUpdateAsync sends the UPDATE immediately (it does NOT wait for SaveChanges):
        //    UPDATE Books SET IsAvailable = 0 WHERE Id = @bookId AND IsAvailable = 1
        //    It returns how many rows changed: 1 = we got the book, 0 = we didn't.
        //    Check and change happen in ONE statement, so two people can't both get the book.
        int claimed = await _db.Books
            .Where(b => b.Id == bookId && b.IsAvailable)
            .ExecuteUpdateAsync(setters => setters.SetProperty(b => b.IsAvailable, false), cancellationToken);

        if (claimed == 0)
        {
            // No commit → rollback (nothing changed anyway). Now find out WHY it failed.
            bool bookExists = await _db.Books.AnyAsync(b => b.Id == bookId, cancellationToken);
            return new BorrowResult(bookExists ? BorrowStatus.BookNotAvailable : BorrowStatus.BookNotFound);
        }

        // 2) Create the loan.
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        var loan = new Loan
        {
            BookId = bookId,
            MemberId = memberId,
            LoanedAt = now,
            DueAt = now.AddDays(_options.LoanDays)
        };
        _db.Loans.Add(loan);
        await _db.SaveChangesAsync(cancellationToken);   // INSERT INTO Loans ... (inside OUR transaction)

        // 3) COMMIT: both changes become permanent together.
        //    If the INSERT above had thrown, we would never get here → rollback → the book
        //    would still be available. That's "all or nothing".
        await transaction.CommitAsync(cancellationToken);
        // AFTER the commit: removing before it could let another request re-cache the OLD row.
        await _cache.RemoveAsync(CacheKeys.Book(bookId), cancellationToken);   // IsAvailable changed

        _logger.LogInformation("Member {MemberId} borrowed book {BookId} (loan {LoanId}, due {DueAt:yyyy-MM-dd})",
            memberId, bookId, loan.Id, loan.DueAt);
        return new BorrowResult(BorrowStatus.Borrowed, loan.Id);
    }

    // ── RENEW (Day 10 Step 9): one table, one SaveChanges ─────────────────────────
    public async Task<RenewStatus> RenewAsync(int loanId, int days, CancellationToken cancellationToken = default)
    {
        // FindAsync: load by primary key. No Include: renewing only changes the Loan row.
        Loan? loan = await _db.Loans.FindAsync([loanId], cancellationToken);

        // The rules, in order: each check only makes sense if the previous one passed.
        if (loan is null)
        {
            return RenewStatus.LoanNotFound;            // 1. does it exist?
        }

        if (loan.ReturnedAt is not null)
        {
            return RenewStatus.AlreadyReturned;         // 2. is it still out?
        }

        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        if (loan.DueAt < now)
        {
            return RenewStatus.Overdue;                 // 3. is it late? (return it first)
        }

        // Push the CURRENT due date later (not "now + days": that could SHORTEN the loan).
        loan.DueAt = loan.DueAt.AddDays(days);
        await _db.SaveChangesAsync(cancellationToken);  // UPDATE Loans SET DueAt = ... WHERE Id = ...

        _logger.LogInformation("Loan {LoanId} renewed by {Days} days, now due {DueAt:yyyy-MM-dd}",
            loanId, days, loan.DueAt);
        return RenewStatus.Renewed;
    }
}
