using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// 2. Register AppDbContext in the Infrastructure project
builder.Services.AddDbContext<EliteLeadsDbContext>(options =>
    options.UseSqlServer(connectionString,
        sql => sql.MigrationsAssembly("EliteLeads.Infrastructure")));

// 3. Register Identity with Custom Entities and long Primary Key
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;

    // User settings
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<EliteLeadsDbContext>()
.AddDefaultTokenProviders();


builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Ensure authentication middleware runs before authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// Seed roles and users at startup if roles are missing
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await EnsureSeedDataAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();

async Task EnsureSeedDataAsync(IServiceProvider services)
{
    var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    var requiredRoles = new[] { "Admin", "Sales Manager", "Sales Rep", "Viewer" };

    // Check if all roles already exist
    bool allExist = true;
    foreach (var r in requiredRoles)
    {
        if (!await roleManager.RoleExistsAsync(r))
        {
            allExist = false;
            break;
        }
    }

    if (allExist)
    {
        return; // nothing to do
    }

    // Create roles with descriptions and permissions
    var rolesToCreate = new[]
    {
        new ApplicationRole
        {
            Name = "Admin",
            RoleName = "Admin",
            NormalizedName = "ADMIN",
            Description = "Full system access, including user management and imports.",
            Permissions = "{\"can_create_users\": true, \"can_import\": true, \"can_manage_leads\": true, \"can_view_reports\": true}"
        },
        new ApplicationRole
        {
            Name = "Sales Manager",
            RoleName = "Sales Manager",
            NormalizedName = "SALES_MANAGER",
            Description = "Oversee sales teams, assign leads, view reports.",
            Permissions = "{\"can_assign_leads\": true, \"can_manage_leads\": true, \"can_view_reports\": true}"
        },
        new ApplicationRole
        {
            Name = "Sales Rep",
            RoleName = "Sales Rep",
            NormalizedName = "SALES_REP",
            Description = "Manage assigned leads, update statuses.",
            Permissions = "{\"can_manage_own_leads\": true}"
        },
        new ApplicationRole
        {
            Name = "Viewer",
            RoleName = "Viewer",
            NormalizedName = "VIEWER",
            Description = "Read-only access to leads and reports.",
            Permissions = "{\"can_view_reports\": true}"
        }
    };

    foreach (var role in rolesToCreate)
    {
        var exists = await roleManager.FindByNameAsync(role.Name);
        if (exists == null)
        {
            var result = await roleManager.CreateAsync(role);
            if (!result.Succeeded)
            {
                throw new Exception($"Failed to create role {role.Name}: {string.Join(',', result.Errors)}");
            }
        }
    }

    // Seed users
    var seedUsers = new[]
    {
        new { Username = "admin", Email = "admin@example.com", Password = "Password@2025", FullName = "System Admin", Role = "Admin" },
        new { Username = "manager1", Email = "manager1@example.com", Password = "Password@2025", FullName = "Sales Manager One", Role = "Sales Manager" },
        new { Username = "rep1", Email = "rep1@example.com", Password = "Password@2025", FullName = "Sales Rep One", Role = "Sales Rep" },
        new { Username = "rep2", Email = "rep2@example.com", Password = "Password@2025", FullName = "Sales Rep Two", Role = "Viewer" },
    };

    foreach (var su in seedUsers)
    {
        var existing = await userManager.FindByEmailAsync(su.Email);
        if (existing != null)
        {
            // Remove existing user so password gets re-created properly
            var del = await userManager.DeleteAsync(existing);
            if (!del.Succeeded)
            {
                throw new Exception($"Failed to delete existing user {su.Email}: {string.Join(',', del.Errors)}");
            }
        }

        var user = new ApplicationUser
        {
            UserName = su.Username,
            Email = su.Email,
            FullName = su.FullName,
            EmailConfirmed = true,
            IsActive = true
        };

        var createRes = await userManager.CreateAsync(user, su.Password);
        if (!createRes.Succeeded)
        {
            throw new Exception($"Failed to create user {su.Email}: {string.Join(',', createRes.Errors)}");
        }

        // Assign roles
        if (su.Role == "Admin")
        {
            // Admin gets all roles
            foreach (var r in requiredRoles)
            {
                await userManager.AddToRoleAsync(user, r);
            }
        }
        else
        {
            await userManager.AddToRoleAsync(user, su.Role);
        }
    }
}
