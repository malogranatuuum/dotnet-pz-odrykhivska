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
[Route("api/orders")]
[Authorize]
[ProducesResponseType(401), ProducesResponseType(403)]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(200), ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetAll(
        [FromQuery] OrderQuery query, CancellationToken ct)
    {
        var ownId = await GetOwnCustomerIdAsync(ct);
        return await QueryOrdersAsync(query, ownId, ct);
    }

    [HttpGet("/api/me/orders")]
    [ProducesResponseType(200), ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetMine(
        [FromQuery] OrderQuery query, CancellationToken ct)
    {
        var customerId = await FindCurrentCustomerIdAsync(ct);
        if (customerId is null)
            return new PagedResult<OrderListItemDto>([], query.Page, query.PageSize, 0);

        return await QueryOrdersAsync(query, customerId, ct);
    }

    [HttpGet("/api/customers/{customerId:int}/orders")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(200), ProducesResponseType(400), ProducesResponseType(404)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetByCustomer(
        int customerId, [FromQuery] OrderQuery query, CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == customerId, ct))
            throw new NotFoundException("Клієнт", customerId);

        return await QueryOrdersAsync(query, customerId, ct);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(200), ProducesResponseType(404)]
    public async Task<ActionResult<OrderDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var order = await LoadDetailsAsync(id, ct) ?? throw new NotFoundException("Замовлення", id);
        await EnsureOwnerAsync(order.CustomerId, ct);
        return order;
    }

    [HttpPost]
    [ProducesResponseType(201), ProducesResponseType(400), ProducesResponseType(404)]
    public async Task<ActionResult<OrderDetailsDto>> Create(CreateOrderDto dto, CancellationToken ct)
    {
        // Для Customer профіль береться з токена, поле з тіла ігнорується
        var customerId = await GetOwnCustomerIdAsync(ct) ?? dto.CustomerId;
        if (customerId is null)
        {
            ModelState.AddModelError(nameof(dto.CustomerId), "Вкажіть клієнта");
            return ValidationProblem();
        }

        var customer = await _db.Customers.FindAsync([customerId.Value], ct)
            ?? throw new NotFoundException("Клієнт", customerId);

        var order = new Order
        {
            CustomerId = customer.Id,
            DeliveryAddress = dto.DeliveryAddress ?? customer.DefaultAddress,
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatus.New
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = order.Id },
            await LoadDetailsAsync(order.Id, ct));
    }

    [HttpPost("{id:int}/items")]
    [ProducesResponseType(201), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<ActionResult<OrderItemDto>> AddItem(int id, AddOrderItemDto dto, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        EnsureItemsEditable(order);

        var dish = await _db.Dishes.FindAsync([dto.DishId], ct)
            ?? throw new NotFoundException("Страва", dto.DishId);

        if (await _db.OrderItems.AnyAsync(i => i.OrderId == id && i.DishId == dish.Id, ct))
            throw new ConflictException("Ця страва вже є в замовленні, змініть її кількість");

        var item = new OrderItem
        {
            OrderId = order.Id,
            DishId = dish.Id,
            Quantity = dto.Quantity,
            UnitPrice = dish.Price
        };
        _db.OrderItems.Add(item);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = order.Id },
            new OrderItemDto(item.Id, dish.Id, dish.Name, item.Quantity,
                item.UnitPrice, item.Quantity * item.UnitPrice));
    }

    [HttpPut("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> UpdateItem(
        int id, int lineId, UpdateOrderItemDto dto, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        EnsureItemsEditable(order);

        var item = await FindItemAsync(id, lineId, ct);
        item.Quantity = dto.Quantity;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> RemoveItem(int id, int lineId, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        EnsureItemsEditable(order);

        var item = await FindItemAsync(id, lineId, ct);
        _db.OrderItems.Remove(item);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:int}/start-cooking")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType(409)]
    public Task<IActionResult> StartCooking(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, OrderStatus.New, OrderStatus.Cooking, ct);

    [HttpPost("{id:int}/dispatch")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType(409)]
    public Task<IActionResult> Dispatch(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, OrderStatus.Cooking, OrderStatus.OnTheWay, ct);

    [HttpPost("{id:int}/deliver")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType(409)]
    public Task<IActionResult> Deliver(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, OrderStatus.OnTheWay, OrderStatus.Delivered, ct);

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType(409)]
    public Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, OrderStatus.New, OrderStatus.Cancelled, ct);

    // ---- Допоміжні методи ----

    private async Task<PagedResult<OrderListItemDto>> QueryOrdersAsync(
        OrderQuery query, int? customerId, CancellationToken ct)
    {
        IQueryable<Order> orders = _db.Orders;

        if (customerId is not null)
            orders = orders.Where(o => o.CustomerId == customerId);

        if (query.Status is not null)
            orders = orders.Where(o => o.Status == query.Status);

        if (query.RestaurantId is not null)
            orders = orders.Where(o => o.Items.Any(i => i.Dish.RestaurantId == query.RestaurantId));

        orders = query.Desc
            ? orders.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            : orders.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id);

        return await orders
            .Select(o => new OrderListItemDto(
                o.Id,
                o.Customer.FullName,
                o.Items.Select(i => i.Dish.Restaurant.Name).FirstOrDefault(),
                o.CreatedAt,
                o.Status,
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .ToPagedResultAsync(query, ct);
    }

    private async Task<int?> FindCurrentCustomerIdAsync(CancellationToken ct)
    {
        var userId = User.GetUserId();
        return await _db.Customers
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);
    }

    // null означає без обмеження (Staff, Admin)
    private async Task<int?> GetOwnCustomerIdAsync(CancellationToken ct)
    {
        if (User.IsStaff())
            return null;

        return await FindCurrentCustomerIdAsync(ct)
            ?? throw new ForbiddenException("Обліковий запис не має профілю клієнта");
    }

    private async Task EnsureOwnerAsync(int customerId, CancellationToken ct)
    {
        var ownId = await GetOwnCustomerIdAsync(ct);
        if (ownId is not null && ownId != customerId)
            throw new ForbiddenException("Замовлення належить іншому клієнту");
    }

    private async Task<OrderDetailsDto?> LoadDetailsAsync(int id, CancellationToken ct) =>
        await _db.Orders
            .Where(o => o.Id == id)
            .Select(o => new OrderDetailsDto(
                o.Id, o.CustomerId, o.Customer.FullName, o.DeliveryAddress, o.CreatedAt, o.Status,
                o.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.DishId, i.Dish.Name,
                        i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice))
                    .ToList(),
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .FirstOrDefaultAsync(ct);

    private async Task<Order> FindOrderAsync(int id, CancellationToken ct)
    {
        var order = await _db.Orders.FindAsync([id], ct)
            ?? throw new NotFoundException("Замовлення", id);
        await EnsureOwnerAsync(order.CustomerId, ct);
        return order;
    }

    private async Task<OrderItem> FindItemAsync(int orderId, int lineId, CancellationToken ct) =>
        await _db.OrderItems.FirstOrDefaultAsync(i => i.Id == lineId && i.OrderId == orderId, ct)
            ?? throw new NotFoundException("Позиція замовлення", lineId);

    private static void EnsureItemsEditable(Order order)
    {
        if (order.Status != OrderStatus.New)
            throw new ConflictException(
                $"Позиції можна змінювати лише в статусі New, поточний статус: {order.Status}");
    }

    private async Task<IActionResult> ChangeStatusAsync(
        int id, OrderStatus from, OrderStatus to, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        if (order.Status != from)
            throw new ConflictException($"Перехід {order.Status} → {to} недопустимий");

        order.Status = to;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}