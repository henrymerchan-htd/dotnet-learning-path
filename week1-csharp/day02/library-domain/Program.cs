// =====================================================================
//  Day 2 BUILD: model a small library domain (Book, Member, Loan)
//  - Book   → class (it has state that changes: availability)
//  - Member → class (has identity and a list of loans)
//  - Loan   → record (a fact: who borrowed what and when; never edited)
//  - Address→ record struct (a small value)
//  Run: dotnet run
// =====================================================================

var cleanCode = new Book(1, "Clean Code", "Robert C. Martin", 2008);
var dune = new Book(2, "Dune", "Frank Herbert", 1965);
var ana = new Member(1, "Ana Lopez", new Address("Main St 1", "Springfield"));

Loan loan1 = ana.Borrow(cleanCode, new DateOnly(2026, 12, 1));
Loan loan2 = ana.Borrow(dune, new DateOnly(2026, 12, 10));

Console.WriteLine(loan1);                                   // records print all their values
Console.WriteLine($"Is 'Clean Code' available? {cleanCode.IsAvailable}");   // False

// Business rule: a book that is on loan can't be borrowed again
try
{
    var bob = new Member(2, "Bob", new Address("Oak Ave 5", "Springfield"));
    bob.Borrow(cleanCode, new DateOnly(2026, 12, 5));
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

ana.Return(cleanCode);
Console.WriteLine($"After return, available? {cleanCode.IsAvailable}");     // True

// Overdue check uses the record's computed property
var today = new DateOnly(2026, 12, 30);
foreach (Loan loan in ana.Loans)
{
    Console.WriteLine($"{loan.Book.Title}: due {loan.DueDate}, overdue on {today}? {loan.IsOverdue(today)}");
}


// =====================================================================
//  TYPES
// =====================================================================

public class Book
{
    public Book(int id, string title, string author, int year)
    {
        Id = id;
        Title = title;
        Author = author;
        Year = year;
    }

    public int Id { get; }
    public string Title { get; }
    public string Author { get; }
    public int Year { get; }
    public bool IsAvailable { get; private set; } = true;   // only the domain can change it

    // "internal": usable inside this project (by Member), but not part of the public API
    internal void MarkBorrowed()
    {
        if (!IsAvailable) throw new InvalidOperationException($"'{Title}' is already on loan.");
        IsAvailable = false;
    }

    internal void MarkReturned() => IsAvailable = true;
}

public class Member(int id, string name, Address address)   // primary constructor
{
    private readonly List<Loan> _loans = [];   // the list object never changes; its contents do

    public int Id { get; } = id;
    public string Name { get; } = name;
    public Address Address { get; } = address;
    public IReadOnlyList<Loan> Loans => _loans;   // outsiders can read, but not add/remove

    public Loan Borrow(Book book, DateOnly date)
    {
        book.MarkBorrowed();                       // throws if it's already on loan
        var loan = new Loan(book, this, date);
        _loans.Add(loan);
        return loan;
    }

    public void Return(Book book) => book.MarkReturned();
}

public record Loan(Book Book, Member Member, DateOnly LoanDate)
{
    public const int LoanDays = 14;                // the same for every loan

    public DateOnly DueDate => LoanDate.AddDays(LoanDays);   // computed, not stored

    public bool IsOverdue(DateOnly today) => today > DueDate;

    // Records print every property by default; override to keep the output short.
    public override string ToString() => $"Loan: '{Book.Title}' to {Member.Name} on {LoanDate}, due {DueDate}";
}

public readonly record struct Address(string Street, string City);   // small value, copied, immutable
