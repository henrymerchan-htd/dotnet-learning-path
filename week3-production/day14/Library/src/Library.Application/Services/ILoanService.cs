namespace Library.Application.Services;

// WRITES for loans. Borrow and return change TWO tables (Loans + Books), so each one must be
// all-or-nothing: a transaction. Renew (Day 10) only changes the Loans row.
public interface ILoanService
{
    Task<BorrowResult> BorrowAsync(int bookId, int memberId, CancellationToken cancellationToken = default);

    Task<ReturnStatus> ReturnAsync(int loanId, CancellationToken cancellationToken = default);

    Task<RenewStatus> RenewAsync(int loanId, int days, CancellationToken cancellationToken = default);
}
