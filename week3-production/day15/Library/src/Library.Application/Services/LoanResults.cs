namespace Library.Application.Services;

// What can happen when someone tries to borrow a book. The controller maps each one to a status code.
public enum BorrowStatus
{
    Borrowed,          // 201
    BookNotFound,      // 404
    MemberNotFound,    // 404
    BookNotAvailable   // 409
}

// The status, plus the new loan's Id when it worked.
public record BorrowResult(BorrowStatus Status, int? LoanId = null);

public enum ReturnStatus
{
    Returned,          // 204
    LoanNotFound,      // 404
    AlreadyReturned    // 409
}

// Day 10 Step 9: what can happen when someone tries to renew a loan.
public enum RenewStatus
{
    Renewed,           // 200 + the updated loan
    LoanNotFound,      // 404
    AlreadyReturned,   // 409
    Overdue            // 409
}
