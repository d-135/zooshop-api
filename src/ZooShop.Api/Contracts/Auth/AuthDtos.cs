using System.ComponentModel.DataAnnotations;

namespace ZooShop.Api.Contracts.Auth;

public record LoginRequest(
    [Required] string Login,
    [Required] string Password);

public record LoginResponse(
    string AccessToken,
    int EmployeeId,
    string FullName,
    string RoleName);

public record CurrentUserResponse(
    int EmployeeId,
    string Login,
    string FullName,
    string RoleName,
    bool IsActive);
