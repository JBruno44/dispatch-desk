using System.Text.Json.Serialization;
using DispatchDesk.Api.Data;
using DispatchDesk.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register services the app needs.
builder.Services.AddControllers()
    // Send enums as text ("Scheduled") rather than numbers in the JSON.
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();   // Interactive API docs at /swagger

// The database: a SQLite file for development. The connection string lives in appsettings.json.
// To use SQL Server instead, swap UseSqlite for UseSqlServer and change the connection string.
builder.Services.AddDbContext<DispatchContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Dispatch")));

// The scheduling rules, and the clock they use (tests swap in a fake one).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<SchedulingService>();
builder.Services.AddScoped<DriverLogService>();

var app = builder.Build();

// Bring the database up to date by applying any migrations it hasn't had yet.
// (Creates the database file the first time the app runs.)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<DispatchContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();
