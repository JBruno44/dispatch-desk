using DispatchDesk.Api.Data;
using DispatchDesk.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DispatchDesk.Api.Controllers;

// Handles web requests to /api/products.
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly DispatchContext _db;

    // ASP.NET Core hands us the database context ("dependency injection").
    public ProductsController(DispatchContext db) => _db = db;

    // GET /api/products  ->  every product, items that need reordering first.
    [HttpGet]
    public async Task<List<Product>> GetAll() =>
        await _db.Products
            .OrderByDescending(p => p.QuantityOnHand <= p.ReorderLevel)
            .ThenBy(p => p.Name)
            .ToListAsync();

    // PUT /api/products/3/quantity  with a body like  { "quantityOnHand": 500 }
    // Used after a yard count or when a supplier delivery arrives.
    [HttpPut("{id}/quantity")]
    public async Task<ActionResult<Product>> SetQuantity(int id, QuantityUpdate update)
    {
        if (update.QuantityOnHand < 0)
            return BadRequest("Quantity can't be negative.");

        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        product.QuantityOnHand = update.QuantityOnHand;
        await _db.SaveChangesAsync();   // EF writes an SQL UPDATE for us.
        return product;
    }
}

public record QuantityUpdate(int QuantityOnHand);
