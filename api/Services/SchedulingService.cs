using DispatchDesk.Api.Data;
using DispatchDesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Api.Services;

// What the order form sends in.
public record OrderLineRequest(int ProductId, int Quantity);
public record CreateOrderRequest(string CustomerName, string JobAddress, DateOnly RequestedDate, List<OrderLineRequest> Lines);

// Either a scheduled order or the reason it couldn't be scheduled. Never both.
public record ScheduleResult(Order? Order, string? Error)
{
    public static ScheduleResult Fail(string error) => new(null, error);
    public static ScheduleResult Ok(Order order) => new(order, null);
}

// The business rules for putting an order on a truck. This is the code a dispatcher
// does in their head: is there enough in the yard, and which truck has room on which day?
public class SchedulingService
{
    // How far past the requested date we'll look for a truck with room.
    public const int MaxDaysAhead = 14;

    private readonly DispatchContext _db;
    private readonly TimeProvider _clock;   // Lets tests pretend it's any date they want.

    public SchedulingService(DispatchContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    public async Task<ScheduleResult> ScheduleAsync(CreateOrderRequest request)
    {
        // 1. Basic checks on what was typed in.
        if (string.IsNullOrWhiteSpace(request.CustomerName))
            return ScheduleResult.Fail("Enter a customer name.");
        if (string.IsNullOrWhiteSpace(request.JobAddress))
            return ScheduleResult.Fail("Enter a job address.");
        if (request.RequestedDate < Today)
            return ScheduleResult.Fail("The delivery date can't be in the past.");
        if (request.Lines is null || request.Lines.Count == 0)
            return ScheduleResult.Fail("Add at least one item to the order.");
        if (request.Lines.Any(l => l.Quantity <= 0))
            return ScheduleResult.Fail("Every quantity must be more than zero.");

        // If the same material was entered twice, add the lines together.
        var wanted = request.Lines
            .GroupBy(l => l.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        // 2. Is there enough of everything in the yard?
        var products = await _db.Products
            .Where(p => wanted.Keys.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        foreach (var (productId, quantity) in wanted)
        {
            if (!products.TryGetValue(productId, out var product))
                return ScheduleResult.Fail($"Product {productId} doesn't exist.");
            if (quantity > product.QuantityOnHand)
                return ScheduleResult.Fail(
                    $"Not enough {product.Name}: the order needs {quantity:N0} {product.Unit}, the yard has {product.QuantityOnHand:N0}.");
        }

        // 3. How heavy is it, and could any truck carry it at all?
        int weight = wanted.Sum(w => w.Value * products[w.Key].WeightLbs);

        var trucks = await _db.Trucks.OrderBy(t => t.Id).ToListAsync();
        if (trucks.Count == 0)
            return ScheduleResult.Fail("There are no trucks set up.");
        if (weight > trucks.Max(t => t.CapacityLbs))
            return ScheduleResult.Fail(
                $"This order weighs {weight:N0} lbs, more than any truck can carry. Split it into smaller orders.");

        // 4. Starting on the requested day, find the first truck with room.
        for (int day = 0; day <= MaxDaysAhead; day++)
        {
            var date = request.RequestedDate.AddDays(day);
            if (!IsDeliveryDay(date)) continue;   // The yard doesn't deliver on weekends.

            var truck = await FirstTruckWithRoomAsync(trucks, date, weight);
            if (truck is null) continue;   // Every truck is full that day: try the next day.

            // 5. Book it: create the order and take the material out of yard stock.
            var order = new Order
            {
                CustomerName = request.CustomerName.Trim(),
                JobAddress = request.JobAddress.Trim(),
                RequestedDate = request.RequestedDate,
                DeliveryDate = date,
                TruckId = truck.Id,
                TotalWeightLbs = weight,
                CreatedAt = _clock.GetUtcNow().UtcDateTime,
                Lines = wanted.Select(w => new OrderLine { ProductId = w.Key, Quantity = w.Value }).ToList(),
            };
            foreach (var (productId, quantity) in wanted)
                products[productId].QuantityOnHand -= quantity;

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();   // One save = one database transaction: all of it happens, or none.
            return ScheduleResult.Ok(order);
        }

        return ScheduleResult.Fail(
            $"No truck has room for {weight:N0} lbs in the {MaxDaysAhead} days after {request.RequestedDate:MMM d}.");
    }

    // Cancelling puts the material back in the yard and frees the truck space.
    public async Task<string?> CancelAsync(int orderId)
    {
        var order = await _db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return "That order doesn't exist.";
        if (order.Status != OrderStatus.Scheduled) return $"Only scheduled orders can be cancelled; this one is {order.Status}.";

        var ids = order.Lines.Select(l => l.ProductId).ToList();
        var products = await _db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        foreach (var line in order.Lines)
            products[line.ProductId].QuantityOnHand += line.Quantity;

        order.Status = OrderStatus.Cancelled;
        await _db.SaveChangesAsync();
        return null;   // null means "no error".
    }

    // Trucks run Monday to Friday.
    public static bool IsDeliveryDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    private async Task<Truck?> FirstTruckWithRoomAsync(List<Truck> trucks, DateOnly date, int weight)
    {
        // Total weight already booked on each truck that day (cancelled orders don't count).
        var loads = await _db.Orders
            .Where(o => o.DeliveryDate == date && o.Status == OrderStatus.Scheduled)
            .GroupBy(o => o.TruckId)
            .Select(g => new { TruckId = g.Key, Lbs = g.Sum(o => o.TotalWeightLbs) })
            .ToDictionaryAsync(x => x.TruckId, x => x.Lbs);

        return trucks.FirstOrDefault(t => loads.GetValueOrDefault(t.Id) + weight <= t.CapacityLbs);
    }
}
