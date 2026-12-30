using FoodDelivery.DAL.Entities;

namespace FoodDelivery.Api.Dtos;

public static class MappingExtensions
{
    public static RestaurantDto ToDto(this Restaurant r) =>
        new(r.Id, r.Name, r.Address, r.MinOrderAmount, r.IsOpen);

    public static DishDto ToDto(this Dish d) =>
        new(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.WeightGrams, d.IsAvailable);
}