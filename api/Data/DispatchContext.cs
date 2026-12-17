using DispatchDesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Api.Data;

// The DbContext is the bridge between C# and the SQL database.
// Each DbSet<T> becomes a table; LINQ queries on it become SQL.
public class DispatchContext : DbContext
{
    public DispatchContext(DbContextOptions<DispatchContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Starting stock so the app isn't empty the first time it runs.
        // Sample numbers, not real Master Construction Products data.
        model.Entity<Product>().HasData(
            new Product { Id = 1, Name = "8\" concrete block",      Unit = "pcs",  QuantityOnHand = 2400, ReorderLevel = 1000 , Supplier = "Titan" },
            new Product { Id = 2, Name = "Precast lintel, 6 ft",    Unit = "pcs",  QuantityOnHand = 35,   ReorderLevel = 40 , Supplier = "Marion Masonry" },
            new Product { Id = 3, Name = "#5 rebar, 20 ft",         Unit = "pcs",  QuantityOnHand = 310,  ReorderLevel = 150 , Supplier = "Powers Steel" },
            new Product { Id = 4, Name = "Masonry sand",            Unit = "tons", QuantityOnHand = 12,   ReorderLevel = 15 , Supplier = "Powers Steel" },
            new Product { Id = 5, Name = "Type S mortar mix",       Unit = "bags", QuantityOnHand = 180,  ReorderLevel = 60 , Supplier = "Powers Steel" }
        );
    }
}
