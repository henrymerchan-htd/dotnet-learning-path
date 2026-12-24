namespace Library.Api.Authorization;

// Day 13 Step 4: the NAMES of our authorization rules, in one place.
// Controllers say [Authorize(Policy = Policies.Librarian)] instead of repeating "Librarian"
// strings everywhere: one typo-proof name, and the RULE behind it lives in AuthorizationSetup.
public static class Policies
{
    public const string Librarian = "Librarian";        // manage books and members
    public const string ActForMember = "ActForMember";  // borrow/return/renew for a member
}

public static class Roles
{
    public const string Librarian = "Librarian";        // the "role" claim inside the token
}

public static class LibraryClaims
{
    // A CUSTOM claim: which library member this login belongs to (e.g. Luis → member 2).
    // The login server puts it in the token; we only read it.
    public const string MemberId = "member_id";
}
