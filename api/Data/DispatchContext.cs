using DispatchDesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Api.Data;

// The DbContext is the bridge between C# and the SQL database.
// Each DbSet<T> becomes a table; LINQ queries on it become SQL.
public class DispatchContext : DbContext
{
    public DispatchContext(DbContextOptions<DispatchContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Truck> Trucks => Set<Truck>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Store the status as readable text ("Scheduled") instead of a number (0).
        model.Entity<Order>().Property(o => o.Status).HasConversion<string>();

        // Most dispatch screens ask "what's going out on this date?", so index that column.
        model.Entity<Order>().HasIndex(o => o.DeliveryDate);

        // Starting data so the app isn't empty the first time it runs.
        // Sample numbers, not real Master Construction Products data.
        model.Entity<Product>().HasData(
            new Product { Id = 1, Name = "8\" concrete block",      Unit = "pcs",  QuantityOnHand = 2400, ReorderLevel = 1000 , Supplier = "Titan",          WeightLbs = 38 },
            new Product { Id = 2, Name = "Precast lintel, 6 ft",    Unit = "pcs",  QuantityOnHand = 35,   ReorderLevel = 40 ,   Supplier = "Marion Masonry", WeightLbs = 150 },
            new Product { Id = 3, Name = "#5 rebar, 20 ft",         Unit = "pcs",  QuantityOnHand = 310,  ReorderLevel = 150 ,  Supplier = "Powers Steel",   WeightLbs = 21 },
            new Product { Id = 4, Name = "Masonry sand",            Unit = "tons", QuantityOnHand = 12,   ReorderLevel = 15 ,   Supplier = "Powers Steel",   WeightLbs = 2000 },
            new Product { Id = 5, Name = "Type S mortar mix",       Unit = "bags", QuantityOnHand = 180,  ReorderLevel = 60 ,   Supplier = "Powers Steel",   WeightLbs = 80 }
        );

        model.Entity<Truck>().HasData(
            new Truck { Id = 1, Name = "Truck 1 (boom flatbed)", CapacityLbs = 24000 },
            new Truck { Id = 2, Name = "Truck 2 (boom flatbed)", CapacityLbs = 24000 },
            new Truck { Id = 3, Name = "Truck 3 (stake bed)",    CapacityLbs = 12000 }
        );
    }
}
