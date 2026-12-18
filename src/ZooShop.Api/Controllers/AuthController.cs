using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts.Auth;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;
using ZooShop.Api.Services;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AppDbContext db, JwtTokenService jwtService, IPasswordHasher<Employee> hasher) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var user = await db.Employees.FirstOrDefaultAsync(e => e.Login == req.Login, ct);
        if (user is null || !user.IsActive)
            return Unauthorized(new { message = "Неверный логин/пароль или учётная запись заблокирована" });

        bool isPasswordValid;
        if (user.Password.StartsWith("AQAAAA")) // Стандартный префикс хеша ASP.NET Identity
        {
            var verifyResult = hasher.VerifyHashedPassword(user, user.Password, req.Password);
            isPasswordValid = verifyResult != PasswordVerificationResult.Failed;
        }
        else
        {
            // Плавная миграция старых тестовых паролей из Модуля 3 в хеш
            isPasswordValid = user.Password == req.Password;
            if (isPasswordValid)
            {
                user.Password = hasher.HashPassword(user, req.Password);
                await db.SaveChangesAsync(ct);
            }
        }

        if (!isPasswordValid)
            return Unauthorized(new { message = "Неверный логин или пароль" });

        var token = jwtService.GenerateToken(user);
        return Ok(new LoginResponse(token, user.EmployeeId, user.FullName, user.RoleName));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken ct)
    {
        var idClaim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var userId))
            return Unauthorized();

        var user = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmployeeId == userId, ct);
        if (user is null || !user.IsActive)
            return Unauthorized();

        return Ok(new CurrentUserResponse(user.EmployeeId, user.Login, user.FullName, user.RoleName, user.IsActive));
    }
}
