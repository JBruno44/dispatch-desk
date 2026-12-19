namespace DispatchDesk.Api.Models;

public enum OrderStatus
{
    Scheduled,   // On a truck for a delivery date.
    Delivered,   // Dropped at the job site.
    Cancelled    // Called off; its material went back into yard stock.
}

// A customer's delivery: who, where, when, which truck and what's on it.
public class Order
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = "";
    public string JobAddress { get; set; } = "";
    public DateOnly RequestedDate { get; set; }   // The day the customer asked for.
    public DateOnly DeliveryDate { get; set; }    // The day it's actually going (may be later if trucks were full).
    public int TruckId { get; set; }              // Foreign key: which truck carries it.
    public Truck? Truck { get; set; }             // Navigation property: EF loads the Truck when asked.
    public OrderStatus Status { get; set; } = OrderStatus.Scheduled;
    public int TotalWeightLbs { get; set; }       // Saved when scheduled, so truck loads are quick to add up.
    public DateTime CreatedAt { get; set; }

    // One order has many lines (one per material). EF creates a foreign key in OrderLines.
    public List<OrderLine> Lines { get; set; } = new();
}

// One material on an order, e.g. "400 × 8" concrete block".
public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
}
