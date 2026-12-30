namespace FoodDelivery.Api.Dtos;

public record RestaurantDto(int Id, string Name, string Address, decimal MinOrderAmount, bool IsOpen);
public record SaveRestaurantDto(string Name, string Address, decimal MinOrderAmount, bool IsOpen);

public record DishDto(int Id, int RestaurantId, string Name, string? Description,
    decimal Price, int WeightGrams, bool IsAvailable);
public record SaveDishDto(int RestaurantId, string Name, string? Description,
    decimal Price, int WeightGrams, bool IsAvailable);