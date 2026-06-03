using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalesforceCRM.Data;
using SalesforceCRM.Models;
using SalesforceCRM.Services;

var builder = WebApplication.CreateBuilder(args);

// =====================
// DB Context
// =====================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()
    )
);

// =====================
// Identity Setup
// =====================
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// =====================
// MVC / Razor Pages
// =====================
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// =====================
// Salesforce Service
// =====================
builder.Services.AddHttpClient();
builder.Services.AddScoped<ISalesforceService, SalesforceService>();

// =====================
// Session
// =====================
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// =====================
// Middleware Pipeline
// =====================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// =====================
// Routes
// =====================
app.MapRazorPages();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();