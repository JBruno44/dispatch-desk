namespace DispatchDesk.Api.Models;

// One kind of material kept in the yard (block, lintels, rebar, sand...).
// Entity Framework turns this class into a "Products" table in the database.
public class Product
{
    public int Id { get; set; }                 // Primary key: EF fills this in automatically.
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";       // How it's counted: "pcs", "bags", "tons"...
    public int QuantityOnHand { get; set; }      // What's in the yard right now.
    public int ReorderLevel { get; set; }        // At or below this, it's time to reorder.
    public string Supplier { get; set; } = "";           // Who we buy it from.
    public int WeightLbs { get; set; }           // Weight of ONE unit, used to work out truck loads.

    // A calculated value: not stored in the database, worked out each time.
    public bool NeedsReorder => QuantityOnHand <= ReorderLevel;
}
