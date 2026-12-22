using System.Linq.Expressions;
using Library.Domain.Entities;

namespace Library.Application.Dtos;

// Day 10 Step 7: RESPONSE DTO for one member (GET /api/members/5, POST /api/members).
public record MemberResponse(int Id, string Name, string Email, DateTime JoinedAt)
{
    // For reads: translated to SQL (only these 4 columns).
    public static readonly Expression<Func<Member, MemberResponse>> Projection =
        m => new MemberResponse(m.Id, m.Name, m.Email, m.JoinedAt);

    // For an entity already in memory (just created): plain C#.
    public static MemberResponse FromEntity(Member m) => new(m.Id, m.Name, m.Email, m.JoinedAt);
}
