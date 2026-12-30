using FoodDelivery.Api.Dtos;
using FoodDelivery.DAL.Data;
using FoodDelivery.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/dishes")]
public class DishesController : ControllerBase
{
    private readonly AppDbContext _db;

    public DishesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/dishes
    [HttpGet]
    public async Task<ActionResult<List<DishDto>>> GetAll(CancellationToken ct)
    {
        return await _db.Dishes
            .OrderBy(d => d.Name)
            .Select(d => d.ToDto())
            .ToListAsync(ct);
    }

    // GET /api/dishes/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DishDto>> GetById(int id, CancellationToken ct)
    {
        var dish = await _db.Dishes.FindAsync([id], ct);
        return dish is null ? NotFound() : dish.ToDto();
    }

    // POST /api/dishes
    [HttpPost]
    public async Task<ActionResult<DishDto>> Create(SaveDishDto dto, CancellationToken ct)
    {
        // Граничний випадок: перевірка унікальності пари (RestaurantId + Name)
        bool exists = await _db.Dishes.AnyAsync(
            d => d.RestaurantId == dto.RestaurantId && d.Name == dto.Name, ct);

        if (exists)
        {
            return Conflict($"Страва з назвою «{dto.Name}» уже є в меню цього ресторану.");
        }

        var dish = new Dish
        {
            RestaurantId = dto.RestaurantId,
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            WeightGrams = dto.WeightGrams,
            IsAvailable = dto.IsAvailable
        };

        _db.Dishes.Add(dish);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = dish.Id }, dish.ToDto());
    }

    // PUT /api/dishes/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveDishDto dto, CancellationToken ct)
    {
        var dish = await _db.Dishes.FindAsync([id], ct);
        if (dish is null)
        {
            return NotFound();
        }

        // Граничний випадок: перевірка дублювання назви у цьому ж ресторані (без урахування поточного запису)
        bool exists = await _db.Dishes.AnyAsync(
            d => d.Id != id && d.RestaurantId == dto.RestaurantId && d.Name == dto.Name, ct);

        if (exists)
        {
            return Conflict($"Страва з назвою «{dto.Name}» уже є в меню цього ресторану.");
        }

        dish.RestaurantId = dto.RestaurantId;
        dish.Name = dto.Name;
        dish.Description = dto.Description;
        dish.Price = dto.Price;
        dish.WeightGrams = dto.WeightGrams;
        dish.IsAvailable = dto.IsAvailable;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/dishes/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var dish = await _db.Dishes.FindAsync([id], ct);
        if (dish is null)
        {
            return NotFound();
        }

        _db.Dishes.Remove(dish);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}