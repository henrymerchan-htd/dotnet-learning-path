namespace LibraryApi.Services;

public enum DeleteBookResult
{
    Deleted,
    NotFound,
    OnLoan
}
