using DispatchDesk.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register services the app needs.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();   // Interactive API docs at /swagger

// The database: a SQLite file for development. The connection string lives in appsettings.json.
// To use SQL Server instead, swap UseSqlite for UseSqlServer and change the connection string.
builder.Services.AddDbContext<DispatchContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Dispatch")));

var app = builder.Build();

// Create the database (and starting stock) the first time the app runs.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<DispatchContext>().Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();
