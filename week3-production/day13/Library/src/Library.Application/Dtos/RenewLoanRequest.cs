using System.ComponentModel.DataAnnotations;

namespace Library.Application.Dtos;

// Day 10 Step 9: REQUEST DTO for POST /api/loans/5/renew   body: { "days": 7 }
// "How many MORE days do you want?" 1–14: a renewal never gives more than a normal loan (LoanDays = 14).
// No [Required]: an int can't be null. A missing "days" arrives as 0, and [Range(1, ...)] catches it.
public record RenewLoanRequest(
    [Range(1, 14, ErrorMessage = "Days must be between {1} and {2}.")]
    int Days);
