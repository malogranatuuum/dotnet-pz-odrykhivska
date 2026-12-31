using System.ComponentModel.DataAnnotations;

namespace FoodDelivery.Api.Dtos;

public record UserListItemDto(int Id, string Email, string Role, bool IsActive, DateTime CreatedAt);

public record ChangeRoleDto(
    [RegularExpression("^(Admin|Staff|Customer)$", ErrorMessage = "Роль: Admin, Staff або Customer")]
    string Role);

public record CustomerListItemDto(int Id, string FullName, string Phone, string? Email, int OrdersCount);