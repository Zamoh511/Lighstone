using Microsoft.EntityFrameworkCore;
using Serilog;
using OrdersInventory.Api.Data;
using OrdersInventory.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Host.UseSerilog((ctx, lc) => lc
    .WriteTo.Console()
    .ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Server=localhost,1433;User Id=sa;Password=Your_password123;TrustServerCertificate=True;";

builder.Services.AddDbContext<OrdersDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddScoped<IOrderService, OrderService>();

// Health checks (includes SQL)
builder.Services.AddHealthChecks()
    .AddSqlServer(connectionString, name: "sqlserver");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.MapControllers();

app.MapHealthChecks("/health");

// Ensure database created and seed in development
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    db.Database.Migrate();
    await SeedData.EnsureSeedDataAsync(db);
}

app.Run();
