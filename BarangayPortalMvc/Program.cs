using BarangayPortalMvc.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC: controllers + Razor views
builder.Services.AddControllersWithViews();

// EF Core with SQLite. The connection string is "BarangayDb" in appsettings.json
// ("Data Source=barangay.db": the database is one file in the project folder).
var connectionString = builder.Configuration.GetConnectionString("BarangayDb")
    ?? throw new InvalidOperationException("Add ConnectionStrings:BarangayDb to appsettings.json.");

builder.Services.AddDbContext<BarangayContext>(options =>
    options.UseSqlite(connectionString));

var app = builder.Build();

// Create barangay.db with its 4 tables and the 6 document types the first time the app runs,
// so nobody has to run a migration.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BarangayContext>();
    db.Database.EnsureCreated();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    // Show the friendly error page in development too, instead of a stack trace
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
