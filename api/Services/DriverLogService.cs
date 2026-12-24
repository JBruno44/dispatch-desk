using DispatchDesk.Api.Data;
using DispatchDesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Api.Services;

// What the driver log holds. The React page prints these as a route sheet.
public record LogLine(string Product, string Unit, int Quantity);
public record LogStop(int Number, int OrderId, string CustomerName, string JobAddress, int WeightLbs, List<LogLine> Lines);
public record LoadItem(string Product, string Unit, int Quantity, int WeightLbs);
public record DriverLog(
    int TruckId, string TruckName, int CapacityLbs, DateOnly Date,
    int TotalWeightLbs,
    List<LoadItem> LoadList,   // Everything the yard crew loads onto the truck, totalled by material.
    List<LogStop> Stops);      // The deliveries, numbered in the order they were booked.

// Builds the sheet a driver takes out for the day: the load list for the yard,
// then each stop with its address and what comes off the truck there.
public class DriverLogService
{
    private readonly DispatchContext _db;
    public DriverLogService(DispatchContext db) => _db = db;

    // Returns null if there's no such truck. A truck with nothing booked gets an empty log.
    public async Task<DriverLog?> BuildAsync(int truckId, DateOnly date)
    {
        var truck = await _db.Trucks.FindAsync(truckId);
        if (truck is null) return null;

        var orders = await _db.Orders
            .Where(o => o.TruckId == truckId && o.DeliveryDate == date && o.Status == OrderStatus.Scheduled)
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .OrderBy(o => o.Id)
            .ToListAsync();

        var stops = orders.Select((o, i) => new LogStop(
            Number: i + 1,
            OrderId: o.Id,
            CustomerName: o.CustomerName,
            JobAddress: o.JobAddress,
            WeightLbs: o.TotalWeightLbs,
            Lines: o.Lines.Select(l => new LogLine(l.Product!.Name, l.Product.Unit, l.Quantity)).ToList()
        )).ToList();

        // Add up each material across every stop, heaviest first, so the crew loads the big items first.
        var loadList = orders
            .SelectMany(o => o.Lines)
            .GroupBy(l => l.Product!)
            .Select(g => new LoadItem(g.Key.Name, g.Key.Unit, g.Sum(l => l.Quantity), g.Sum(l => l.Quantity) * g.Key.WeightLbs))
            .OrderByDescending(item => item.WeightLbs)
            .ToList();

        return new DriverLog(truck.Id, truck.Name, truck.CapacityLbs, date,
            orders.Sum(o => o.TotalWeightLbs), loadList, stops);
    }
}
