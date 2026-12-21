namespace LibraryApi.Models;

// The state of a loan. NOT a database column: it is CALCULATED from ReturnedAt, DueAt and "now".
//   ReturnedAt has a value         → Returned
//   not returned, DueAt < now      → Overdue
//   not returned, DueAt >= now     → Open
public enum LoanStatus
{
    Open,
    Returned,
    Overdue
}
