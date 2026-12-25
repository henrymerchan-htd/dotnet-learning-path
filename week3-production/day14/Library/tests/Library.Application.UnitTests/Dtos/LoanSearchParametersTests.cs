using System.ComponentModel.DataAnnotations;
using Library.Application.Dtos;

namespace Library.Application.UnitTests.Dtos;

// Day 12 Step 2: LoanSearchParameters is a CLASS with normal properties, so the plain
// Validator DOES see its rules: [Range] on Page + IValidatableObject (from ≤ to).
public class LoanSearchParametersTests
{
    // Helper: runs the attributes first, then Validate() (the same order as ASP.NET Core).
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    // [InlineData]: simple constant values (numbers, strings, bools, enums).
    [Theory]
    [InlineData(1)]              // the smallest valid page
    [InlineData(2)]
    [InlineData(int.MaxValue)]   // the largest valid page
    public void Page_OneOrMore_IsValid(int page)
    {
        var search = new LoanSearchParameters { Page = page };

        Assert.Empty(Validate(search));
    }

    [Theory]
    [InlineData(0)]    // one below the limit
    [InlineData(-1)]
    public void Page_BelowOne_IsInvalid(int page)
    {
        var search = new LoanSearchParameters { Page = page };

        ValidationResult error = Assert.Single(Validate(search));   // exactly ONE error...
        Assert.Contains(nameof(LoanSearchParameters.Page), error.MemberNames);   // ...on Page
        Assert.Equal("Page must be 1 or more.", error.ErrorMessage);
    }

    // [MemberData] + TheoryData: for values an attribute CAN'T hold.
    // Attributes only accept constants, and a DateTime is not a constant → [InlineData] is impossible.
    // TheoryData<...> is typed: each { } row must match (DateTime?, DateTime?, bool).
    public static TheoryData<DateTime?, DateTime?, bool> DateRanges => new()
    {
        //  from                      to                        isValid
        { null,                      null,                      true  },   // no filter
        { new DateTime(2026, 1, 1),  null,                      true  },   // only from
        { null,                      new DateTime(2026, 1, 1),  true  },   // only to
        { new DateTime(2026, 1, 1),  new DateTime(2026, 1, 1),  true  },   // the same day is OK
        { new DateTime(2026, 1, 1),  new DateTime(2026, 2, 1),  true  },
        { new DateTime(2026, 2, 1),  new DateTime(2026, 1, 1),  false },   // from AFTER to
    };

    [Theory]
    [MemberData(nameof(DateRanges))]
    public void FromAndTo_MustBeInOrder(DateTime? from, DateTime? to, bool expectedValid)
    {
        var search = new LoanSearchParameters { From = from, To = to };

        List<ValidationResult> errors = Validate(search);

        Assert.Equal(expectedValid, errors.Count == 0);
        if (!expectedValid)
        {
            Assert.Equal("'to' must be on or after 'from'.", Assert.Single(errors).ErrorMessage);
        }
    }
}
