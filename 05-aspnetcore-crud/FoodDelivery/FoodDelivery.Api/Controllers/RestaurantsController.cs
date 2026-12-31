using FoodDelivery.Api.Auth;
using FoodDelivery.Api.Dtos;
using FoodDelivery.Api.Errors;
using FoodDelivery.DAL.Data;
using FoodDelivery.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
[Authorize(Policy = Policies.AdminOnly)]
public class RestaurantsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RestaurantsController(AppDbContext db) => _db = db;

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    public async Task<ActionResult<List<RestaurantDto>>> GetAll(CancellationToken ct) =>
        await _db.Restaurants.OrderBy(r => r.Name).Select(r => r.ToDto()).ToListAsync(ct);

    [HttpGet("open")]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    public async Task<ActionResult<List<RestaurantDto>>> GetOpen(CancellationToken ct) =>
        await _db.Restaurants.Where(r => r.IsOpen).OrderBy(r => r.Name)
            .Select(r => r.ToDto()).ToListAsync(ct);

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(200), ProducesResponseType(404)]
    public async Task<ActionResult<RestaurantDto>> GetById(int id, CancellationToken ct)
    {
        var restaurant = await FindAsync(id, ct);
        return restaurant.ToDto();
    }

    [HttpGet("{id:int}/dishes")]
    [AllowAnonymous]
    [ProducesResponseType(200), ProducesResponseType(404)]
    public async Task<ActionResult<List<DishDto>>> GetDishes(int id, CancellationToken ct)
    {
        await FindAsync(id, ct);

        return await _db.Dishes.Where(d => d.RestaurantId == id).OrderBy(d => d.Price)
            .Select(d => d.ToDto()).ToListAsync(ct);
    }

    [HttpPost]
    [ProducesResponseType(201), ProducesResponseType(400), ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(409)]
    public async Task<ActionResult<RestaurantDto>> Create(SaveRestaurantDto dto, CancellationToken ct)
    {
        await EnsureNameIsFreeAsync(dto.Name, null, ct);

        var restaurant = new Restaurant();
        Apply(restaurant, dto);
        _db.Restaurants.Add(restaurant);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = restaurant.Id }, restaurant.ToDto());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Update(int id, SaveRestaurantDto dto, CancellationToken ct)
    {
        var restaurant = await FindAsync(id, ct);
        await EnsureNameIsFreeAsync(dto.Name, id, ct);
        Apply(restaurant, dto);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(204), ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var restaurant = await FindAsync(id, ct);

        if (await _db.Dishes.AnyAsync(d => d.RestaurantId == id, ct))
            throw new ConflictException("Ресторан не можна видалити: у ньому є страви");

        _db.Restaurants.Remove(restaurant);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<Restaurant> FindAsync(int id, CancellationToken ct) =>
        await _db.Restaurants.FindAsync([id], ct)
            ?? throw new NotFoundException("Ресторан", id);

    private async Task EnsureNameIsFreeAsync(string name, int? currentId, CancellationToken ct)
    {
        if (await _db.Restaurants.AnyAsync(r => r.Id != currentId && r.Name == name, ct))
            throw new ConflictException($"Ресторан «{name}» уже існує");
    }

    private static void Apply(Restaurant restaurant, SaveRestaurantDto dto)
    {
        restaurant.Name = dto.Name;
        restaurant.Address = dto.Address;
        restaurant.MinOrderAmount = dto.MinOrderAmount;
        restaurant.IsOpen = dto.IsOpen;
    }
}