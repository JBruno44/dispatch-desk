using DispatchDesk.Api.Data;
using DispatchDesk.Api.Models;
using DispatchDesk.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly DispatchContext _db;
    private readonly SchedulingService _scheduler;

    public OrdersController(DispatchContext db, SchedulingService scheduler)
    {
        _db = db;
        _scheduler = scheduler;
    }

    // GET /api/orders?date=2026-12-19  ->  every order going out that day, with its items.
    [HttpGet]
    public async Task<List<Order>> GetForDate([FromQuery] DateOnly date) =>
        await _db.Orders
            .Where(o => o.DeliveryDate == date)
            .Include(o => o.Lines).ThenInclude(l => l.Product)   // also load each line's product (a SQL JOIN)
            .OrderBy(o => o.TruckId).ThenBy(o => o.Id)
            .ToListAsync();

    // POST /api/orders  ->  schedule a new order on the first truck with room.
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        var result = await _scheduler.ScheduleAsync(request);
        if (result.Error is not null)
            return BadRequest(new { error = result.Error });

        return CreatedAtAction(nameof(GetForDate), new { date = result.Order!.DeliveryDate }, new
        {
            result.Order.Id,
            result.Order.DeliveryDate,
            result.Order.RequestedDate,
            result.Order.TruckId,
            result.Order.TotalWeightLbs,
        });
    }

    // POST /api/orders/7/cancel
    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var error = await _scheduler.CancelAsync(id);
        return error is null ? NoContent() : BadRequest(new { error });
    }
}
