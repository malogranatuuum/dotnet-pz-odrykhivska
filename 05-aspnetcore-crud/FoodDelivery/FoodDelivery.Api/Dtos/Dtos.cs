using System.ComponentModel.DataAnnotations;

namespace FoodDelivery.Api.Dtos;

public record RestaurantDto(int Id, string Name, string Address, decimal MinOrderAmount, bool IsOpen);

public record SaveRestaurantDto(
    [StringLength(100, MinimumLength = 2)] string Name,
    [StringLength(200, MinimumLength = 1)] string Address,
    [Range(0, 1_000_000)] decimal MinOrderAmount,
    bool IsOpen);

public record DishDto(int Id, int RestaurantId, string Name, string? Description,
    decimal Price, int WeightGrams, bool IsAvailable);

public record SaveDishDto(
    [Range(1, int.MaxValue)] int RestaurantId,
    [StringLength(100, MinimumLength = 2)] string Name,
    [StringLength(500)] string? Description,
    [Range(0.01, 1_000_000)] decimal Price,
    [Range(1, 5000)] int WeightGrams,
    bool IsAvailable);

public record DishListItemDto(int Id, string Name, string RestaurantName,
    decimal Price, int WeightGrams, bool IsAvailable);

public record DishDetailsDto(int Id, int RestaurantId, string RestaurantName, string Name,
    string? Description, decimal Price, int WeightGrams, bool IsAvailable);

public class DishQuery : PageQuery
{
    public int? RestaurantId { get; set; }

    [StringLength(100)]
    public string? Search { get; set; }

    public bool OnlyAvailable { get; set; }

    [RegularExpression("^(name|price)$", ErrorMessage = "sortBy: name або price")]
    public string? SortBy { get; set; }

    public bool Desc { get; set; }
}