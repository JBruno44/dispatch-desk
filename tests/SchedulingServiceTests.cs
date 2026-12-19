using DispatchDesk.Api.Data;
using DispatchDesk.Api.Models;
using DispatchDesk.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Tests;

// Each test gets a brand-new database that lives only in memory, filled with the
// app's starting data: 3 trucks (24,000 / 24,000 / 12,000 lbs) and 5 products,
// e.g. 2,400 concrete blocks at 38 lbs each.
public class SchedulingServiceTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 18);    // a Friday
    private static readonly DateOnly Monday = new(2026, 12, 21);   // the next delivery day

    private readonly SqliteConnection _connection;
    private readonly DispatchContext _db;
    private readonly SchedulingService _scheduler;

    public SchedulingServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();   // The in-memory database exists as long as this connection stays open.
        _db = new DispatchContext(new DbContextOptionsBuilder<DispatchContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _scheduler = new SchedulingService(_db, new FixedClock(Today));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    // 400 blocks × 38 lbs = 15,200 lbs.
    private static CreateOrderRequest BlockOrder(int blocks, DateOnly? date = null) =>
        new("Test Builder", "100 Main St", date ?? Monday, new() { new OrderLineRequest(ProductId: 1, Quantity: blocks) });

    [Fact]
    public async Task Puts_first_order_on_truck_1_for_the_requested_day()
    {
        var result = await _scheduler.ScheduleAsync(BlockOrder(400));

        Assert.Null(result.Error);
        Assert.Equal(1, result.Order!.TruckId);
        Assert.Equal(Monday, result.Order.DeliveryDate);
        Assert.Equal(15_200, result.Order.TotalWeightLbs);
    }

    [Fact]
    public async Task Moves_to_the_next_truck_when_the_first_is_full()
    {
        await _scheduler.ScheduleAsync(BlockOrder(400));          // Truck 1: 15,200 of 24,000 lbs
        var second = await _scheduler.ScheduleAsync(BlockOrder(400)); // won't fit on Truck 1 (30,400)

        Assert.Equal(2, second.Order!.TruckId);
        Assert.Equal(Monday, second.Order.DeliveryDate);
    }

    [Fact]
    public async Task Moves_to_the_next_day_when_every_truck_is_full()
    {
        await _scheduler.ScheduleAsync(BlockOrder(600));   // 22,800 lbs -> Truck 1
        await _scheduler.ScheduleAsync(BlockOrder(600));   // 22,800 lbs -> Truck 2
        var third = await _scheduler.ScheduleAsync(BlockOrder(600)); // too heavy for Truck 3 (12,000), others full

        Assert.Null(third.Error);
        Assert.Equal(Monday.AddDays(1), third.Order!.DeliveryDate);
        Assert.Equal(1, third.Order.TruckId);
        Assert.Equal(Monday, third.Order.RequestedDate);   // still remembers what the customer asked for
    }

    [Fact]
    public async Task Takes_the_material_out_of_yard_stock()
    {
        await _scheduler.ScheduleAsync(BlockOrder(400));

        var block = await _db.Products.FindAsync(1);
        Assert.Equal(2_000, block!.QuantityOnHand);   // 2,400 - 400
    }

    [Fact]
    public async Task Refuses_an_order_the_yard_cant_fill_and_changes_nothing()
    {
        var result = await _scheduler.ScheduleAsync(BlockOrder(5_000));

        Assert.Null(result.Order);
        Assert.Contains("Not enough", result.Error);
        Assert.Equal(2_400, (await _db.Products.FindAsync(1))!.QuantityOnHand);
        Assert.Empty(_db.Orders);
    }

    [Fact]
    public async Task Refuses_an_order_heavier_than_any_truck()
    {
        // 30 lintels × 150 lbs + 600 blocks × 38 lbs = 27,300 lbs, over the 24,000 lb limit.
        var request = new CreateOrderRequest("Test Builder", "100 Main St", Monday, new()
        {
            new OrderLineRequest(2, 30),
            new OrderLineRequest(1, 600),
        });

        var result = await _scheduler.ScheduleAsync(request);

        Assert.Contains("more than any truck", result.Error);
    }

    [Fact]
    public async Task Refuses_a_date_in_the_past()
    {
        var result = await _scheduler.ScheduleAsync(BlockOrder(10, Today.AddDays(-1)));

        Assert.Contains("past", result.Error);
    }

    [Fact]
    public async Task A_weekend_request_goes_out_on_monday()
    {
        var saturday = new DateOnly(2026, 12, 19);

        var result = await _scheduler.ScheduleAsync(BlockOrder(100, saturday));

        Assert.Equal(Monday, result.Order!.DeliveryDate);
        Assert.Equal(saturday, result.Order.RequestedDate);
    }

    [Fact]
    public async Task When_friday_is_full_the_order_rolls_to_monday_not_saturday()
    {
        await _scheduler.ScheduleAsync(BlockOrder(600, Today));   // Truck 1, Friday
        await _scheduler.ScheduleAsync(BlockOrder(600, Today));   // Truck 2, Friday
        var third = await _scheduler.ScheduleAsync(BlockOrder(600, Today));

        Assert.Equal(Monday, third.Order!.DeliveryDate);
    }

    [Fact]
    public async Task Cancelling_puts_the_material_back_and_frees_the_truck()
    {
        var first = await _scheduler.ScheduleAsync(BlockOrder(600));
        var error = await _scheduler.CancelAsync(first.Order!.Id);

        Assert.Null(error);
        Assert.Equal(2_400, (await _db.Products.FindAsync(1))!.QuantityOnHand);

        // Truck 1 has room again, so the next order goes on it.
        var next = await _scheduler.ScheduleAsync(BlockOrder(600));
        Assert.Equal(1, next.Order!.TruckId);
    }

    // A clock stuck on one date, so the tests give the same answer every day.
    private class FixedClock(DateOnly date) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
