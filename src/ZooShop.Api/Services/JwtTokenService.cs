using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ZooShop.Api.Data.Entities;

namespace ZooShop.Api.Services;

public class JwtTokenService
{
    public string GenerateToken(Employee user)
    {
        var secret = Environment.GetEnvironmentVariable("JWT_SECRET")
            ?? throw new InvalidOperationException("JWT_SECRET не задан в .env");
        var issuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "ZooShopApi";
        var audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "ZooShopClient";
        var expiresMinutes = int.TryParse(Environment.GetEnvironmentVariable("JWT_EXPIRES_MINUTES"), out var m) ? m : 60;

        var claims = new List<Claim>
        {
            new("userId", user.EmployeeId.ToString()),
            new(ClaimTypes.NameIdentifier, user.EmployeeId.ToString()),
            new("login", user.Login),
            new(ClaimTypes.Name, user.Login),
            new(ClaimTypes.Role, user.RoleName),
            new("role", user.RoleName)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
