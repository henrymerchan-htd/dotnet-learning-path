// =====================================================================
//  Day 4 BUILD: 15 LINQ katas on a seeded list of loans
//  (overdue books, top borrowers, totals by month...)
//  Try to solve each kata yourself first, then compare with the answer.
//  Run: dotnet run
// =====================================================================

var today = new DateOnly(2026, 12, 15);

List<Member> members =
[
    new(1, "Ana"), new(2, "Bob"), new(3, "Cy"), new(4, "Dee")
];

List<Book> books =
[
    new(1, "Clean Code", "Robert C. Martin", "Programming", 2008),
    new(2, "Dune", "Frank Herbert", "Sci-Fi", 1965),
    new(3, "Refactoring", "Martin Fowler", "Programming", 1999),
    new(4, "Neuromancer", "William Gibson", "Sci-Fi", 1984),
    new(5, "The Hobbit", "J.R.R. Tolkien", "Fantasy", 1937),
    new(6, "Domain-Driven Design", "Eric Evans", "Programming", 2003)
];

List<Loan> loans =
[
    new(1, 1, 1, new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 12), 0m),
    new(2, 2, 1, new DateOnly(2026, 10, 20), null, 0m),
    new(3, 3, 2, new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 25), 1.50m),
    new(4, 5, 2, new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 20), 0m),
    new(5, 4, 3, new DateOnly(2026, 11, 28), null, 0m),
    new(6, 1, 3, new DateOnly(2026, 12, 1), null, 0m),
    new(7, 6, 1, new DateOnly(2026, 12, 5), null, 0m),
    new(8, 2, 2, new DateOnly(2026, 9, 15), new DateOnly(2026, 10, 10), 2.75m)
];

// ---------------------------------------------------------------------
// 1. Where: loans that are still open (not returned)
// ---------------------------------------------------------------------
var open = loans.Where(l => l.ReturnedOn is null).ToList();
Print(1, "Open loans", open.Select(l => $"loan {l.Id}"));

// 2. Where + computed rule: overdue loans (open and past due date)
var overdue = loans.Where(l => l.IsOverdue(today)).ToList();
Print(2, "Overdue loans", overdue.Select(l => $"loan {l.Id} (due {l.DueDate})"));

// 3. Select: just the titles of all books
Print(3, "All titles", books.Select(b => b.Title));

// 4. OrderBy / ThenBy: books by genre, then by year
Print(4, "Books by genre, then year",
    books.OrderBy(b => b.Genre).ThenBy(b => b.Year).Select(b => $"{b.Genre}: {b.Title} ({b.Year})"));

// 5. First / FirstOrDefault: the oldest book, and a book that doesn't exist
Book oldest = books.OrderBy(b => b.Year).First();               // throws if the list is empty
Book? missing = books.FirstOrDefault(b => b.Title == "Missing"); // null if nothing matches
Print(5, "Oldest book / missing", [oldest.Title, missing?.Title ?? "(null)"]);

// 6. Any / All: is anything overdue? did every loan start this year?
Print(6, "Any overdue? All in 2026?",
    [loans.Any(l => l.IsOverdue(today)).ToString(), loans.All(l => l.LoanedOn.Year == 2026).ToString()]);

// 7. Count + Sum: how many loans had a fee, and the total of fees
int withFee = loans.Count(l => l.Fee > 0);
decimal totalFees = loans.Sum(l => l.Fee);
Print(7, "Loans with fee / total fees", [withFee.ToString(), totalFees.ToString()]);

// 8. GroupBy: number of loans per member
var loansPerMember = loans
    .GroupBy(l => l.MemberId)
    .Select(g => $"member {g.Key}: {g.Count()} loans");
Print(8, "Loans per member", loansPerMember);

// 9. Join: loans with the member's name and the book's title
var details = loans
    .Join(members, l => l.MemberId, m => m.Id, (l, m) => new { Loan = l, Member = m })
    .Join(books, x => x.Loan.BookId, b => b.Id, (x, b) => $"{x.Member.Name} borrowed {b.Title}");
Print(9, "Loan details", details);

// 10. Top borrowers: GroupBy + OrderByDescending + Take
var topBorrowers = loans
    .GroupBy(l => l.MemberId)
    .OrderByDescending(g => g.Count())
    .Take(2)
    .Select(g => $"{members.First(m => m.Id == g.Key).Name} ({g.Count()})");
Print(10, "Top 2 borrowers", topBorrowers);

// 11. Totals by month: GroupBy on a composite key (year + month)
var perMonth = loans
    .GroupBy(l => new { l.LoanedOn.Year, l.LoanedOn.Month })
    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
    .Select(g => $"{g.Key.Year}-{g.Key.Month:00}: {g.Count()} loans, fees {g.Sum(l => l.Fee)}");
Print(11, "Totals by month", perMonth);

// 12. Distinct: which genres have ever been borrowed
var borrowedGenres = loans
    .Select(l => books.First(b => b.Id == l.BookId).Genre)
    .Distinct();
Print(12, "Borrowed genres", borrowedGenres);

// 13. Members who never borrowed anything (Where + !Any)
var neverBorrowed = members.Where(m => !loans.Any(l => l.MemberId == m.Id)).Select(m => m.Name);
Print(13, "Members who never borrowed", neverBorrowed);

// 14. Average loan length (only returned loans), in days
double averageDays = loans
    .Where(l => l.ReturnedOn is not null)
    .Average(l => l.ReturnedOn!.Value.DayNumber - l.LoanedOn.DayNumber);
Print(14, "Average loan length (days)", [averageDays.ToString("F1")]);

// 15. ToDictionary + Max: the latest loan date for each book that was borrowed
Dictionary<int, DateOnly> lastLoanByBook = loans
    .GroupBy(l => l.BookId)
    .ToDictionary(g => g.Key, g => g.Max(l => l.LoanedOn));
Print(15, "Last loan date per book", lastLoanByBook.Select(kv => $"book {kv.Key}: {kv.Value}"));

// ---------------------------------------------------------------------
// BONUS: deferred execution. A LINQ query doesn't run until you loop over it
// (or call ToList/Count/First...). It's a RECIPE, not a result.
// ---------------------------------------------------------------------
Console.WriteLine("\n--- Deferred execution ---");
var recipe = books.Where(b => b.Year > 2000);   // nothing runs yet
Console.WriteLine($"Before adding: {recipe.Count()}");
books.Add(new Book(7, "The Phoenix Project", "Gene Kim", "Business", 2013));
Console.WriteLine($"After adding:  {recipe.Count()}");   // the query runs AGAIN, so it sees the new book

var snapshot = books.Where(b => b.Year > 2000).ToList();   // ToList() runs it NOW and stores the result
books.Add(new Book(8, "Accelerate", "Nicole Forsgren", "Business", 2018));
Console.WriteLine($"Snapshot still: {snapshot.Count}");


// ---------------------------------------------------------------------
static void Print(int number, string title, IEnumerable<string> lines)
{
    Console.WriteLine($"\n{number}. {title}");
    foreach (string line in lines)
    {
        Console.WriteLine($"   {line}");
    }
}

// =====================================================================
//  TYPES
// =====================================================================
public record Member(int Id, string Name);

public record Book(int Id, string Title, string Author, string Genre, int Year);

public record Loan(int Id, int BookId, int MemberId, DateOnly LoanedOn, DateOnly? ReturnedOn, decimal Fee)
{
    public DateOnly DueDate => LoanedOn.AddDays(14);

    public bool IsOverdue(DateOnly today) => ReturnedOn is null && today > DueDate;
}
