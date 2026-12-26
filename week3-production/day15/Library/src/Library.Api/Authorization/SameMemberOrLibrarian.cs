using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Library.Api.Authorization;

// Day 13 Step 4: a CUSTOM rule that needs DATA from the request ("which member?").
// A role alone can't say "Luis may borrow for member 2 but not for member 1".
//
//   requirement = WHAT must be true    ("act for this member")
//   handler     = HOW to check it      (librarian → yes; else member_id claim == the member)
//   resource    = the data to check    (the member id: int)
//
// (NestJS: a custom Guard that reads req.user AND req.body/params.)
public class SameMemberOrLibrarianRequirement : IAuthorizationRequirement;

public class SameMemberOrLibrarianHandler : AuthorizationHandler<SameMemberOrLibrarianRequirement, int>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SameMemberOrLibrarianRequirement requirement,
        int memberId)
    {
        ClaimsPrincipal user = context.User;

        // A librarian can act for ANY member (e.g. at the front desk).
        if (user.IsInRole(Roles.Librarian))
        {
            context.Succeed(requirement);
        }
        // A member can act only for THEMSELVES.
        else if (user.FindFirst(LibraryClaims.MemberId)?.Value == memberId.ToString(CultureInfo.InvariantCulture))
        {
            context.Succeed(requirement);
        }

        // Not calling Succeed = "no" → the caller gets 403.
        return Task.CompletedTask;
    }
}
