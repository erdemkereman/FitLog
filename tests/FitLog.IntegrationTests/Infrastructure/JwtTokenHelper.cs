using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace FitLog.IntegrationTests.Infrastructure;

public static class JwtTokenHelper
{
    public static string GenerateToken(
        int userId = 1,
        string username = "testuser",
        string role = "User",
        bool expired = false)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role)
        };

        var key = new SymmetricSecurityKey(
            Convert.FromBase64String(
                FitLogWebApplicationFactory.JwtKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: FitLogWebApplicationFactory.JwtIssuer,
            audience: FitLogWebApplicationFactory.JwtAudience,
            claims: claims,
            expires: expired
                ? DateTime.UtcNow.AddMinutes(-10)
                : DateTime.UtcNow.AddMinutes(60),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}