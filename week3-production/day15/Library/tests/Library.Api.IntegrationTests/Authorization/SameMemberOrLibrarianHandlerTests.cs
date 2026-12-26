using System.Security.Claims;
using Library.Api.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace Library.Api.IntegrationTests.Authorization;

// Day 13 Step 5: a UNIT test of the policy handler: no HTTP, no app, no tokens.
// The handler is plain C#, so we build a ClaimsPrincipal by hand and ask it directly.
// (It lives here because it needs Library.Api; a bigger project would have Library.Api.UnitTests.)
public class SameMemberOrLibrarianHandlerTests
{
    private static ClaimsPrincipal User(string? role = null, string? memberId = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, "someone") };
        if (role is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        if (memberId is not null)
        {
            claims.Add(new Claim(LibraryClaims.MemberId, memberId));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"));
    }

    [Theory]
    [InlineData("Librarian", null, 1, true)]     // a librarian → any member
    [InlineData("Librarian", null, 99, true)]
    [InlineData(null, "2", 2, true)]             // a member → themselves
    [InlineData(null, "2", 1, false)]            // a member → someone else ❌
    [InlineData(null, null, 1, false)]           // logged in, but no member_id ❌
    [InlineData("Reader", "3", 2, false)]        // another role doesn't help ❌
    public async Task Handler_DecidesWhoCanActForAMember(string? role, string? memberClaim, int memberId, bool expected)
    {
        var requirement = new SameMemberOrLibrarianRequirement();
        var context = new AuthorizationHandlerContext([requirement], User(role, memberClaim), resource: memberId);

        await new SameMemberOrLibrarianHandler().HandleAsync(context);

        Assert.Equal(expected, context.HasSucceeded);
    }
}
