using BarangayPortalMvc.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC: controllers + Razor views
builder.Services.AddControllersWithViews();

// EF Core with MySQL (XAMPP's MariaDB or MySQL 8) through the Pomelo provider.
// The connection string is "BarangayDb" in appsettings.json.
var connectionString = builder.Configuration.GetConnectionString("BarangayDb")
    ?? throw new InvalidOperationException("Add ConnectionStrings:BarangayDb to appsettings.json.");

ServerVersion serverVersion;
try
{
    serverVersion = ServerVersion.AutoDetect(connectionString);     // asks the server which version it runs
}
catch
{
    serverVersion = new MariaDbServerVersion(new Version(10, 4, 32)); // XAMPP's MariaDB, if MySQL isn't up yet
}

builder.Services.AddDbContext<BarangayContext>(options =>
    options.UseMySql(connectionString, serverVersion));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    // Show the friendly "start MySQL" page in development too, instead of a stack trace
    app.UseExceptionHandler("/Home/Error");
}

app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
