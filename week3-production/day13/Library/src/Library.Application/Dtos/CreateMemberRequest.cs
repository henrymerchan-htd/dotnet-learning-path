using System.ComponentModel.DataAnnotations;
using Library.Domain.Entities;

namespace Library.Application.Dtos;

// Day 10 Step 7: REQUEST DTO for POST /api/members.
// Limits match MemberConfiguration (Name 100, Email 200).
// [EmailAddress] only checks the SHAPE ("has an @ in a sensible place"). Whether the email is
// already USED needs the database, so that is NOT validation: the service checks it (→ 409).
public record CreateMemberRequest(
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, ErrorMessage = "Name can't be longer than {1} characters.")]
    string Name,

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email is not a valid email address.")]
    [StringLength(200, ErrorMessage = "Email can't be longer than {1} characters.")]
    string Email)
{
    // Emails are compared lower-case and without spaces, so "Ana@Example.com " = "ana@example.com".
    public string NormalizedEmail => Email.Trim().ToLowerInvariant();

    public Member ToEntity(DateTime joinedAt) => new()
    {
        Name = Name.Trim(),
        Email = NormalizedEmail,
        JoinedAt = joinedAt
    };
}
