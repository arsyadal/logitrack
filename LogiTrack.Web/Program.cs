using LogiTrack.Application.Interfaces;
using LogiTrack.Application.Services;
using LogiTrack.Infrastructure.Data;
using LogiTrack.Infrastructure.Repositories;
using LogiTrack.Web.Hubs;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((ctx, lc) => lc
    .WriteTo.Console()
    .WriteTo.File("logs/logitrack-.log", rollingInterval: RollingInterval.Day));

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<IShipmentRepository, ShipmentRepository>();
builder.Services.AddScoped<IShipmentItemRepository, ShipmentItemRepository>();
builder.Services.AddScoped<IShipmentDocumentRepository, ShipmentDocumentRepository>();
builder.Services.AddScoped<IPartRepository, PartRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IBuyerRepository, BuyerRepository>();

// Services
builder.Services.AddScoped<ShipmentService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<PartService>();
builder.Services.AddScoped<DashboardService>();

// SignalR
builder.Services.AddSignalR();

// MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapHub<ShipmentHub>("/hubs/shipment");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Seed data on startup
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync();
    await SeedData.SeedAsync(context);
}

app.Run();
