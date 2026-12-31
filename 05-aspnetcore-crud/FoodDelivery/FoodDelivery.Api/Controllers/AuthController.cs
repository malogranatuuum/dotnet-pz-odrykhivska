using FoodDelivery.Api.Auth;
using FoodDelivery.Api.Dtos;
using FoodDelivery.Api.Errors;
using FoodDelivery.DAL.Data;
using FoodDelivery.DAL.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly TokenService _tokens;

    public AuthController(AppDbContext db, IPasswordHasher<User> hasher, TokenService tokens)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
    }

    [HttpPost("register")]
    [ProducesResponseType(201), ProducesResponseType(400), ProducesResponseType(409)]
    public async Task<ActionResult<MeDto>> Register(RegisterDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException($"Користувач з email {email} уже існує");

        var role = await _db.Roles.FirstAsync(r => r.Name == RoleNames.Customer, ct);
        var user = new User { Email = email, RoleId = role.Id, CreatedAt = DateTime.UtcNow };
        user.PasswordHash = _hasher.HashPassword(user, dto.Password);

        var customer = new Customer
        {
            FullName = dto.FullName.Trim(),
            Phone = dto.Phone,
            DefaultAddress = dto.DefaultAddress.Trim(),
            User = user
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);

        return Created("/api/me", new MeDto(user.Id, user.Email, role.Name,
            customer.Id, customer.FullName, customer.Phone, customer.DefaultAddress));
    }

    [HttpPost("login")]
    [ProducesResponseType(200), ProducesResponseType(400), ProducesResponseType(401)]
    public async Task<ActionResult<TokenDto>> Login(LoginDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || !user.IsActive
            || _hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password)
                == PasswordVerificationResult.Failed)
        {
            return Problem(statusCode: 401, title: "Не вдалося увійти",
                detail: "Неправильний email або пароль");
        }

        return _tokens.CreateToken(user);
    }
}