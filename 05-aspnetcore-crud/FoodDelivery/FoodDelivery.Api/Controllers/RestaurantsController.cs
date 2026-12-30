using FoodDelivery.Api.Dtos;
using FoodDelivery.DAL.Data;
using FoodDelivery.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RestaurantsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<RestaurantDto>>> GetAll(CancellationToken ct)
    {
        return await _db.Restaurants
            .OrderBy(r => r.Name)
            .Select(r => r.ToDto())
            .ToListAsync(ct);
    }

    [HttpGet("open")]
    public async Task<ActionResult<List<RestaurantDto>>> GetOpen(CancellationToken ct)
    {
        return await _db.Restaurants
            .Where(r => r.IsOpen)
            .OrderBy(r => r.Name)
            .Select(r => r.ToDto())
            .ToListAsync(ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RestaurantDto>> GetById(int id, CancellationToken ct)
    {
        var restaurant = await _db.Restaurants.FindAsync([id], ct);
        return restaurant is null ? NotFound() : restaurant.ToDto();
    }

    [HttpGet("{id:int}/dishes")]
    public async Task<ActionResult<List<DishDto>>> GetDishes(int id, CancellationToken ct)
    {
        if (!await _db.Restaurants.AnyAsync(r => r.Id == id, ct))
        {
            return NotFound();
        }

        return await _db.Dishes
            .Where(d => d.RestaurantId == id)
            .OrderBy(d => d.Price)
            .Select(d => d.ToDto())
            .ToListAsync(ct);
    }

    [HttpPost]
    public async Task<ActionResult<RestaurantDto>> Create(SaveRestaurantDto dto, CancellationToken ct)
    {
        var restaurant = new Restaurant
        {
            Name = dto.Name,
            Address = dto.Address,
            MinOrderAmount = dto.MinOrderAmount,
            IsOpen = dto.IsOpen
        };
        _db.Restaurants.Add(restaurant);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = restaurant.Id }, restaurant.ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveRestaurantDto dto, CancellationToken ct)
    {
        var restaurant = await _db.Restaurants.FindAsync([id], ct);
        if (restaurant is null)
        {
            return NotFound();
        }

        restaurant.Name = dto.Name;
        restaurant.Address = dto.Address;
        restaurant.MinOrderAmount = dto.MinOrderAmount;
        restaurant.IsOpen = dto.IsOpen;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var restaurant = await _db.Restaurants.FindAsync([id], ct);
        if (restaurant is null)
        {
            return NotFound();
        }

        _db.Restaurants.Remove(restaurant);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}