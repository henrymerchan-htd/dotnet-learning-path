using Library.Application.Dtos;

namespace Library.Application.UnitTests.Dtos;

public class CreateMemberRequestTests
{
    // Each row = input → expected. (Jest: it.each`input | expected`)
    [Theory]
    [InlineData("ana@example.com", "ana@example.com")]
    [InlineData("Ana@Example.COM", "ana@example.com")]        // lower-case
    [InlineData("  ana@example.com  ", "ana@example.com")]    // trimmed
    [InlineData(" ANA@EXAMPLE.COM ", "ana@example.com")]      // both
    public void NormalizedEmail_IsTrimmedAndLowerCase(string email, string expected)
    {
        var request = new CreateMemberRequest("Ana", email);

        Assert.Equal(expected, request.NormalizedEmail);
    }

    [Fact]
    public void ToEntity_UsesNormalizedEmailAndTheGivenDate()
    {
        var joinedAt = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc);
        var request = new CreateMemberRequest("  Ana  ", " Ana@Example.com ");

        var member = request.ToEntity(joinedAt);

        Assert.Equal("Ana", member.Name);
        Assert.Equal("ana@example.com", member.Email);
        Assert.Equal(joinedAt, member.JoinedAt);
    }
}
