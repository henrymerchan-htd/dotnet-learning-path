namespace Library.Application.Services;

public enum DeleteBookResult
{
    Deleted,
    NotFound,
    OnLoan,
    HasLoanHistory   // Day 9 Step 8: the book was borrowed before; we keep the history (→ 409)
}
