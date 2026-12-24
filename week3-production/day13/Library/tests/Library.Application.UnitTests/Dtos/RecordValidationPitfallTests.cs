using System.ComponentModel.DataAnnotations;
using Library.Application.Dtos;

namespace Library.Application.UnitTests.Dtos;

// Day 12 Step 2: a "LEARNING TEST" = a test that pins down how a library REALLY behaves.
//
// Our request records put the rules on the constructor PARAMETERS (Day 10):
//     public record CreateBookRequest([Range(1450, 2100)] int Year)
// ASP.NET Core's [ApiController] validation knows about records and reads those parameter
// attributes. The plain System.ComponentModel.DataAnnotations.Validator does NOT: it only
// reads attributes on PROPERTIES, so it sees no rules at all.
//
// Lesson: record rules can't be unit-tested with Validator. Test them through HTTP
// (integration tests, Step 5+), where the real MVC validation runs.
public class RecordValidationPitfallTests
{
    [Fact]
    public void Validator_IgnoresRulesOnRecordConstructorParameters()
    {
        var invalid = new CreateBookRequest(Title: "", Author: "", Year: 3000);   // 3 broken rules
        var results = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(invalid, new ValidationContext(invalid), results, validateAllProperties: true);

        Assert.True(isValid);     // "valid"?! The Validator never saw the rules.
        Assert.Empty(results);
    }
}
