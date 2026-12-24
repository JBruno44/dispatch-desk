using DispatchDesk.Api.Data;
using DispatchDesk.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Tests;

// Same setup as the scheduling tests: a fresh in-memory database with the starting
// trucks and products. Orders are booked through SchedulingService, the way the app does it.
// Product weights: block 38 lbs, lintel 150 lbs, rebar 21 lbs, mortar 80 lbs per unit.
public class DriverLogServiceTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 18);    // a Friday
    private static readonly DateOnly Monday = new(2026, 12, 21);

    private readonly SqliteConnection _connection;
    private readonly DispatchContext _db;
    private readonly SchedulingService _scheduler;
    private readonly DriverLogService _logs;

    public DriverLogServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new DispatchContext(new DbContextOptionsBuilder<DispatchContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _scheduler = new SchedulingService(_db, new FixedClock(Today));
        _logs = new DriverLogService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task<int> Book(string customer, params (int productId, int qty)[] lines)
    {
        var request = new CreateOrderRequest(customer, $"{customer} job site", Monday,
            lines.Select(l => new OrderLineRequest(l.productId, l.qty)).ToList());
        var result = await _scheduler.ScheduleAsync(request);
        Assert.Null(result.Error);
        return result.Order!.Id;
    }

    [Fact]
    public async Task Lists_the_stops_in_booking_order_numbered_from_one()
    {
        await Book("Sunrise Homes", (1, 100));
        await Book("Coastal Builders", (5, 10));

        var log = await _logs.BuildAsync(truckId: 1, Monday);

        Assert.Equal(new[] { "Sunrise Homes", "Coastal Builders" }, log!.Stops.Select(s => s.CustomerName));
        Assert.Equal(new[] { 1, 2 }, log.Stops.Select(s => s.Number));
        Assert.Equal("Sunrise Homes job site", log.Stops[0].JobAddress);
    }

    [Fact]
    public async Task Totals_each_material_across_all_stops_for_the_load_list()
    {
        await Book("Sunrise Homes", (1, 100), (2, 4));   // 3,800 + 600 lbs
        await Book("Coastal Builders", (1, 50));         // 1,900 lbs

        var log = await _logs.BuildAsync(1, Monday);

        var block = Assert.Single(log!.LoadList, i => i.Product == "8\" concrete block");
        Assert.Equal(150, block.Quantity);
        Assert.Equal(5_700, block.WeightLbs);
        Assert.Equal(2, log.LoadList.Count);
        Assert.Equal(6_300, log.TotalWeightLbs);
        Assert.Equal("8\" concrete block", log.LoadList[0].Product);   // heaviest first
    }

    [Fact]
    public async Task Leaves_out_cancelled_orders_and_other_trucks_loads()
    {
        var cancelled = await Book("Lakeside Pools", (1, 100));
        await Book("Palm Custom Homes", (1, 500));   // 19,000 lbs: still fits on Truck 1
        await Book("Oak Ridge", (1, 300));           // 11,400 lbs: too much for Truck 1 now, goes on Truck 2
        await _scheduler.CancelAsync(cancelled);

        var truck1 = await _logs.BuildAsync(1, Monday);
        var truck2 = await _logs.BuildAsync(2, Monday);

        Assert.Equal("Palm Custom Homes", Assert.Single(truck1!.Stops).CustomerName);
        Assert.Equal("Oak Ridge", Assert.Single(truck2!.Stops).CustomerName);
    }

    [Fact]
    public async Task A_truck_with_nothing_booked_gets_an_empty_log()
    {
        var log = await _logs.BuildAsync(3, Monday);

        Assert.Equal("Truck 3 (stake bed)", log!.TruckName);
        Assert.Empty(log.Stops);
        Assert.Empty(log.LoadList);
        Assert.Equal(0, log.TotalWeightLbs);
    }

    [Fact]
    public async Task Returns_null_for_a_truck_that_does_not_exist()
    {
        Assert.Null(await _logs.BuildAsync(99, Monday));
    }
}
