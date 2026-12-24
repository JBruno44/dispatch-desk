using DispatchDesk.Api.Data;
using DispatchDesk.Api.Models;
using DispatchDesk.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TrucksController : ControllerBase
{
    private readonly DispatchContext _db;
    public TrucksController(DispatchContext db) => _db = db;

    // GET /api/trucks?date=2026-12-19  ->  each truck with how much weight is booked on it that day.
    [HttpGet]
    public async Task<IActionResult> GetWithLoads([FromQuery] DateOnly date)
    {
        var loads = await _db.Orders
            .Where(o => o.DeliveryDate == date && o.Status == OrderStatus.Scheduled)
            .GroupBy(o => o.TruckId)
            .Select(g => new { TruckId = g.Key, Lbs = g.Sum(o => o.TotalWeightLbs), Stops = g.Count() })
            .ToListAsync();

        var trucks = await _db.Trucks.OrderBy(t => t.Id).ToListAsync();

        return Ok(trucks.Select(t =>
        {
            var load = loads.FirstOrDefault(l => l.TruckId == t.Id);
            return new { t.Id, t.Name, t.CapacityLbs, LoadLbs = load?.Lbs ?? 0, Stops = load?.Stops ?? 0 };
        }));
    }

    // GET /api/trucks/1/log?date=2026-12-21  ->  the driver log (route sheet) for one truck and day.
    [HttpGet("{id}/log")]
    public async Task<IActionResult> GetDriverLog(int id, [FromQuery] DateOnly date, [FromServices] DriverLogService logs)
    {
        var log = await logs.BuildAsync(id, date);
        return log is null ? NotFound(new { error = $"There's no truck #{id}." }) : Ok(log);
    }
}
