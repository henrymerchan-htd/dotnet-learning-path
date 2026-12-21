namespace LibraryApi.Services;

// WRITES for loans. Each method changes TWO tables (Loans + Books), so each one must be
// all-or-nothing: a transaction.
public interface ILoanService
{
    Task<BorrowResult> BorrowAsync(int bookId, int memberId, CancellationToken cancellationToken = default);

    Task<ReturnStatus> ReturnAsync(int loanId, CancellationToken cancellationToken = default);
}
