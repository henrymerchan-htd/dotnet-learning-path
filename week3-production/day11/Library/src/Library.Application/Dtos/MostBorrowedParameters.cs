using System.ComponentModel.DataAnnotations;

namespace Library.Application.Dtos;

// Day 10 Step 4: QUERY PARAMETERS for GET /api/reports/most-borrowed?top=5&from=...&to=...
// Single-field rule → attribute ([Range]). Two-field rule → Validate(...).
public class MostBorrowedParameters : IValidatableObject
{
    [Range(1, 50, ErrorMessage = "Top must be between {1} and {2}.")]
    public int Top { get; set; } = 5;

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From is not null && To is not null && From > To)
        {
            yield return new ValidationResult("'to' must be on or after 'from'.", [nameof(To)]);
        }
    }
}
