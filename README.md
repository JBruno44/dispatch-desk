# Dispatch Desk

Order scheduling and yard inventory for a building-materials supplier, built with **C# / ASP.NET Core**, **Entity Framework Core**, **SQL** and **React**.

I work as a dispatcher at a supplier that delivers concrete block, lintels, rebar and other materials to builders. Every day I enter orders, check what's in the yard, fit each delivery onto a truck with room, and print the next day's routes, mostly by hand. Dispatch Desk is the tool I'd want for that job.

![Daily board showing three trucks, their loads and their stops](docs/daily-board.jpg)

## What it does

- **Order entry.** Customer, job address, delivery date and any number of materials, with a running weight total.
- **Automatic scheduling.** Each order goes on the first truck with enough weight capacity left on the requested day. If every truck is full, or the day is a weekend, it moves to the next weekday that has room, and the board shows that it was moved.
- **Stock checks.** An order is refused if the yard doesn't have enough of a material. Scheduling takes the material out of stock; cancelling puts it back.
- **Daily board.** One column per truck with a load bar, its stops and what's on each one.
- **Driver logs.** A printable route sheet for each truck and day: a load list for the yard crew (each material totalled across every stop, with a checkbox), then the numbered stops with addresses, items and a line for the customer to sign.
- **Yard inventory.** Stock levels, reorder points, suppliers, and quick count corrections after a yard walk.

| New order | Yard inventory |
|---|---|
| ![Order form with two materials and an estimated weight](docs/new-order.jpg) | ![Inventory table with reorder flags](docs/inventory.jpg) |

![Driver log for Truck 1: a load list with checkboxes, then three numbered stops with signature lines](docs/driver-log.jpg)

## How it's built

```
React (Vite)  ──fetch──>  ASP.NET Core Web API  ──EF Core──>  SQLite / SQL Server
web/                      api/Controllers                     api/Migrations
                          api/Services/SchedulingService.cs
```

- **`api/Services/SchedulingService.cs`** holds the business rules: validate the order, check stock, total the weight, find the first truck and weekday with room, then book it and update stock in a single save (one database transaction).
- **`api/Controllers/`** are thin: they turn HTTP requests into calls to the service and return JSON.
- **`api/Models/`** define the tables: `Product`, `Truck`, `Order` and `OrderLine` (one order has many lines).
- **`api/Migrations/`** are Entity Framework Core migrations, applied automatically when the API starts. The app uses SQLite for development; switching to SQL Server is a one-line change in `Program.cs` plus a connection string.
- **`api/Services/DriverLogService.cs`** builds a truck's route sheet for a day: its stops in booking order and the load list.
- **`tests/`** has xUnit tests for the scheduling rules and the driver logs, run against a fresh in-memory SQLite database with a fixed clock so results don't depend on today's date.

## Run it locally

Needs the [.NET 8 SDK](https://dotnet.microsoft.com/download) and [Node.js](https://nodejs.org).

```bash
# 1. API (creates dispatch.db with sample data on first run)
dotnet run --project api

# 2. In a second terminal: the React app
npm --prefix web install
npm --prefix web run dev
```

Open http://localhost:5173. API docs are at http://localhost:5078/swagger.

Run the tests with:

```bash
dotnet test
```

## Next steps

- Reorder stops on a driver log to match the route
- Mark deliveries as delivered from the board
- Move orders between trucks by hand

All product, truck and customer data in this repo is sample data.
