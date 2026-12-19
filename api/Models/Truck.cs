namespace DispatchDesk.Api.Models;

// A delivery truck. Each day it can carry orders up to its weight capacity.
public class Truck
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int CapacityLbs { get; set; }   // Most weight it can legally carry in one day's loads.
}
