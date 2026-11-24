using InventorySystem.Authorization;
using InventorySystem.Data;
using InventorySystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity — users, roles, password rules, lockout
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false; // admins create accounts
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Login cookie — 15-minute idle timeout (same as Access)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
    options.SlidingExpiration = true;
});

// Permission policies — the ONE place that maps permissions to roles
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build())                       // Every page needs login
    .AddPolicy(Policies.ItemAccess, p => p.RequireRole(Roles.Analyst, Roles.Admin, Roles.SuperAdmin))
    .AddPolicy(Policies.ManageReferenceData, p => p.RequireRole(Roles.Admin, Roles.SuperAdmin))
    .AddPolicy(Policies.InventoryReports, p => p.RequireRole(Roles.Admin, Roles.SuperAdmin))
    .AddPolicy(Policies.ViewAuditLog, p => p.RequireRole(Roles.Admin, Roles.SuperAdmin))
    .AddPolicy(Policies.ManageAnalysts, p => p.RequireRole(Roles.Admin, Roles.SuperAdmin))
    .AddPolicy(Policies.ManageAdmins, p => p.RequireRole(Roles.SuperAdmin))
    .AddPolicy(Policies.ManageSettings, p => p.RequireRole(Roles.SuperAdmin));

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Create roles + first Super Admin
await DbSeeder.SeedAsync(app.Services);

// Fake data + test users - only development environment
if (app.Environment.IsDevelopment())  // this is always true in development
{
    await DevDataSeeder.SeedAsync(app.Services);
}



if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();   // who are you? — must come BEFORE UseAuthorization
app.UseAuthorization();    // are you allowed?

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();