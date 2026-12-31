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
[Route("api/dishes")]
[Authorize(Policy = Policies.AdminOnly)]
public class DishesController : ControllerBase
{
    private readonly AppDbContext _db;

    public DishesController(AppDbContext db) => _db = db;

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(200), ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<DishListItemDto>>> GetAll(
        [FromQuery] DishQuery query, CancellationToken ct)
    {
        IQueryable<Dish> dishes = _db.Dishes;

        if (query.RestaurantId is not null)
            dishes = dishes.Where(d => d.RestaurantId == query.RestaurantId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            dishes = dishes.Where(d => d.Name.ToLower().Contains(search));
        }

        if (query.OnlyAvailable)
            dishes = dishes.Where(d => d.IsAvailable);

        dishes = (query.SortBy, query.Desc) switch
        {
            ("price", false) => dishes.OrderBy(d => d.Price).ThenBy(d => d.Id),
            ("price", true) => dishes.OrderByDescending(d => d.Price).ThenBy(d => d.Id),
            (_, true) => dishes.OrderByDescending(d => d.Name).ThenBy(d => d.Id),
            _ => dishes.OrderBy(d => d.Name).ThenBy(d => d.Id)
        };

        return await dishes
            .Select(d => new DishListItemDto(
                d.Id, d.Name, d.Restaurant.Name, d.Price, d.WeightGrams, d.IsAvailable))
            .ToPagedResultAsync(query, ct);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(200), ProducesResponseType(404)]
    public async Task<ActionResult<DishDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var dish = await _db.Dishes
            .Where(d => d.Id == id)
            .Select(d => new DishDetailsDto(d.Id, d.RestaurantId, d.Restaurant.Name,
                d.Name, d.Description, d.Price, d.WeightGrams, d.IsAvailable))
            .FirstOrDefaultAsync(ct);

        return dish ?? throw new NotFoundException("Страва", id);
    }

    [HttpPost]
    [ProducesResponseType(201), ProducesResponseType(400), ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<ActionResult<DishDto>> Create(SaveDishDto dto, CancellationToken ct)
    {
        await EnsureCanSaveAsync(dto, null, ct);

        var dish = new Dish();
        Apply(dish, dto);
        _db.Dishes.Add(dish);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = dish.Id }, dish.ToDto());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Update(int id, SaveDishDto dto, CancellationToken ct)
    {
        var dish = await _db.Dishes.FindAsync([id], ct)
            ?? throw new NotFoundException("Страва", id);

        await EnsureCanSaveAsync(dto, id, ct);
        Apply(dish, dto);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(204), ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var dish = await _db.Dishes.FindAsync([id], ct)
            ?? throw new NotFoundException("Страва", id);

        if (await _db.OrderItems.AnyAsync(i => i.DishId == id, ct))
            throw new ConflictException("Страву не можна видалити: вона є в замовленнях");

        _db.Dishes.Remove(dish);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task EnsureCanSaveAsync(SaveDishDto dto, int? currentId, CancellationToken ct)
    {
        if (!await _db.Restaurants.AnyAsync(r => r.Id == dto.RestaurantId, ct))
            throw new NotFoundException("Ресторан", dto.RestaurantId);

        if (await _db.Dishes.AnyAsync(d => d.Id != currentId
                && d.RestaurantId == dto.RestaurantId && d.Name == dto.Name, ct))
            throw new ConflictException($"Страва «{dto.Name}» уже є в меню цього ресторану");
    }

    private static void Apply(Dish dish, SaveDishDto dto)
    {
        dish.RestaurantId = dto.RestaurantId;
        dish.Name = dto.Name;
        dish.Description = dto.Description;
        dish.Price = dto.Price;
        dish.WeightGrams = dto.WeightGrams;
        dish.IsAvailable = dto.IsAvailable;
    }
}