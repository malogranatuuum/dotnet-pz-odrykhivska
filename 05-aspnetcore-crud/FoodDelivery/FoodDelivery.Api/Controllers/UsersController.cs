using FoodDelivery.Api.Auth;
using FoodDelivery.Api.Dtos;
using FoodDelivery.Api.Errors;
using FoodDelivery.Api.Extensions;
using FoodDelivery.DAL.Data;
using FoodDelivery.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = Policies.AdminOnly)]
[ProducesResponseType(401), ProducesResponseType(403)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(200), ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<UserListItemDto>>> GetAll(
        [FromQuery] PageQuery query, CancellationToken ct) =>
        await _db.Users
            .OrderBy(u => u.Id)
            .Select(u => new UserListItemDto(u.Id, u.Email, u.Role.Name, u.IsActive, u.CreatedAt))
            .ToPagedResultAsync(query, ct);

    [HttpPut("{id:int}/role")]
    [ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> ChangeRole(int id, ChangeRoleDto dto, CancellationToken ct)
    {
        var user = await _db.Users.FindAsync([id], ct)
            ?? throw new NotFoundException("Користувач", id);

        if (id == User.GetUserId() && dto.Role != RoleNames.Admin)
            throw new ConflictException("Не можна зняти роль Admin із себе");

        var role = await _db.Roles.FirstAsync(r => r.Name == dto.Role, ct);
        user.RoleId = role.Id;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}