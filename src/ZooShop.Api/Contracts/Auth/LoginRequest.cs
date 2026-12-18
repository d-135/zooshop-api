using System.ComponentModel.DataAnnotations;

namespace ZooShop.Api.Contracts.Auth;

public record LoginRequest(
    [Required] string Login,
    [Required] string Password);
