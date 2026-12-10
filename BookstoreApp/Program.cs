using System.Globalization;
using BookstoreApp.Data;
using BookstoreApp.Services;
using Microsoft.EntityFrameworkCore;
using BookstoreApp.Helpers;
using BookstoreApp.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<OrderService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => { o.IdleTimeout = TimeSpan.FromHours(2); o.Cookie.HttpOnly = true; o.Cookie.IsEssential = true; });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // db.Database.Migrate();

    // First start: create the default administrator. Change this password after logging in!
    if (!db.Users.Any())
    {
        db.Users.Add(new AppUser { Username = "admin", FullName = "Administrator", Role = "Admin", PasswordHash = PasswordService.Hash("Admin@123") });
        db.SaveChanges();
    }
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Store/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
// Two websites from one project: "Store" = buyers, "Staff" = staff, empty = both.
var siteMode = app.Configuration["SiteMode"];
app.Use(async (context, next) =>
{
    var controller = context.Request.RouteValues["controller"]?.ToString();
    var isStorePage = string.Equals(controller, "Store", StringComparison.OrdinalIgnoreCase);
    var isErrorPage = string.Equals(context.Request.RouteValues["action"]?.ToString(), "Error", StringComparison.OrdinalIgnoreCase);

    // Buyer website: staff pages do not exist here.
    if (siteMode == "Store" && controller != null && !isStorePage)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    // Staff website: buyer pages send you to the staff area.
    if (siteMode == "Staff" && isStorePage && !isErrorPage)
    {
        context.Response.Redirect("/Books");
        return;
    }
    await next();
});
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Store}/{action=Index}/{id?}");

app.Run();