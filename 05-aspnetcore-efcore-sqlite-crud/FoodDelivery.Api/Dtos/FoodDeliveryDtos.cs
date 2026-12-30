using FoodDelivery.DAL.Entities;

namespace FoodDelivery.Api.Dtos;

// DTO для ресторанів (група каталогу)
public record RestaurantDto(
    int Id,
    string Name,
    string Address,
    decimal MinOrderAmount,
    bool IsOpen);

public record SaveRestaurantDto(
    string Name,
    string Address,
    decimal MinOrderAmount,
    bool IsOpen);

// DTO для страв (елемент каталогу)
public record DishDto(
    int Id,
    int RestaurantId,
    string Name,
    string? Description,
    decimal Price,
    int WeightGrams,
    bool IsAvailable);

public record SaveDishDto(
    int RestaurantId,
    string Name,
    string? Description,
    decimal Price,
    int WeightGrams,
    bool IsAvailable);

// Методи розширення для ручного мапінгу Entity -> DTO
public static class MappingExtensions
{
    public static RestaurantDto ToDto(this Restaurant restaurant) =>
        new(
            restaurant.Id,
            restaurant.Name,
            restaurant.Address,
            restaurant.MinOrderAmount,
            restaurant.IsOpen);

    public static DishDto ToDto(this Dish dish) =>
        new(
            dish.Id,
            dish.RestaurantId,
            dish.Name,
            dish.Description,
            dish.Price,
            dish.WeightGrams,
            dish.IsAvailable);
}