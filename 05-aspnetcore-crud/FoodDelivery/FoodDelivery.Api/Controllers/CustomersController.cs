using FoodDelivery.Api.Auth;
using FoodDelivery.Api.Dtos;
using FoodDelivery.Api.Extensions;
using FoodDelivery.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Policy = Policies.StaffOnly)]
[ProducesResponseType(401), ProducesResponseType(403)]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomersController(AppDbContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(200), ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<CustomerListItemDto>>> GetAll(
        [FromQuery] PageQuery query, CancellationToken ct) =>
        await _db.Customers
            .OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => new CustomerListItemDto(c.Id, c.FullName, c.Phone,
                c.User != null ? c.User.Email : null, c.Orders.Count))
            .ToPagedResultAsync(query, ct);
}