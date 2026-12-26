using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Library.Api.IntegrationTests.Authorization;

// Day 13 Step 5: the tests are their own tiny "login server".
//
//   1. TestAuth.Key: a random signing key, NEW on every test run (never stored anywhere).
//   2. UseTestJwt(): tells the API under test "trust tokens signed with THIS key,
//      from THIS issuer, for THIS audience". The REAL JwtBearer validation still runs.
//   3. CreateToken(...): signs tokens for test users (Librarian, member 2...).
//
// (NestJS: JwtService.sign() with a test secret, then .set('Authorization', `Bearer ${token}`).)
public static class TestAuth
{
    public const string Issuer = "library-tests";
    public const string Audience = "library-api";
    public static readonly SymmetricSecurityKey Key = new(RandomNumberGenerator.GetBytes(32));

    // Called from the factories' ConfigureWebHost → ConfigureTestServices.
    // PostConfigure runs AFTER Program.cs configured JwtBearer, so these values win.
    public static IServiceCollection UseTestJwt(this IServiceCollection services) =>
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = Issuer,
                ValidAudience = Audience,
                IssuerSigningKey = Key,
                ClockSkew = TimeSpan.Zero   // default is 5 min of tolerance; zero makes "expired" exact
            };
        });

    public static string CreateToken(
        TestUser user,
        DateTime? expires = null,
        string issuer = Issuer,
        string audience = Audience,
        SecurityKey? key = null)
    {
        DateTime exp = expires ?? DateTime.UtcNow.AddHours(1);
        var claims = new Dictionary<string, object>
        {
            ["sub"] = user.Name,
            ["unique_name"] = user.Name,   // → User.Identity.Name
        };
        if (user.Role is not null)
        {
            claims["role"] = user.Role;
        }

        if (user.MemberId is not null)
        {
            claims["member_id"] = user.MemberId.Value.ToString(CultureInfo.InvariantCulture);
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = exp.AddHours(-2),
            NotBefore = exp.AddHours(-2),
            Expires = exp,
            SigningCredentials = new SigningCredentials(key ?? Key, SecurityAlgorithms.HmacSha256)
        });
    }

    // client.As(TestUsers.Librarian): every request from this client carries that user's token.
    public static HttpClient As(this HttpClient client, TestUser user)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(user));
        return client;
    }

    public static HttpClient CreateClientAs<TProgram>(this WebApplicationFactory<TProgram> factory, TestUser user)
        where TProgram : class =>
        factory.CreateClient().As(user);
}

public record TestUser(string Name, string? Role = null, int? MemberId = null);

// The people in our tests. Member ids match the seed data (1 = Ana Torres, 2 = Luis Gómez).
public static class TestUsers
{
    public static readonly TestUser Librarian = new("ana", Role: "Librarian");
    public static readonly TestUser Member1 = new("ana-torres", MemberId: 1);
    public static readonly TestUser Member2 = new("luis", MemberId: 2);
}
