
using ThirdSpace.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;
using ThirdSpace.Models;
using ThirdSpace.Repositories;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using ThirdSpace.Middleware;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();


// IDENTITY CONFIGURATION
builder.Services.AddDefaultIdentity<User>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;

    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+ ";

})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();


// APPLICATION COOKIE CONFIGURATION
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Login";

    options.Events.OnRedirectToLogin = context =>
    {
        if (string.Equals(
            context.Request.Headers["X-Requested-With"],
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        }

        var destination =
            context.Request.Path.StartsWithSegments("/Admin")
                ? "/Admin/Login"
                : context.RedirectUri;

        context.Response.Redirect(destination);

        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (string.Equals(
            context.Request.Headers["X-Requested-With"],
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }

        return Task.CompletedTask;
    };

    options.Events.OnValidatePrincipal = async context =>
    {
        // Retain Identity's security-stamp validation.
        await SecurityStampValidator.ValidatePrincipalAsync(context);

        if (context.Principal?.Identity?.IsAuthenticated != true)
            return;

        var userManager = context.HttpContext.RequestServices
            .GetRequiredService<UserManager<User>>();

        var userId = context.Principal?
            .FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return;

        var currentUser =
            await userManager.FindByIdAsync(userId);

        if (currentUser == null || currentUser.IsSuspended)
        {
            context.RejectPrincipal();

            await context.HttpContext.SignOutAsync(
                IdentityConstants.ApplicationScheme);
        }
    };
});


// AUTHORIZATION POLICIES
builder.Services.AddAuthorization(options =>
{
    ThirdSpace.Security.AuthorizationPolicies.Configure(options);
});

builder.Services.AddSingleton<
    Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
    ThirdSpace.Security.PostOwnerAuthorizationHandler>();


// VALIDATE IDENTITY COOKIE ON EVERY REQUEST
builder.Services.Configure<
    Microsoft.AspNetCore.Identity.SecurityStampValidatorOptions>(
    options =>
    {
        options.ValidationInterval = TimeSpan.Zero;
    });


// MVC AND RAZOR PAGES
builder.Services.AddControllersWithViews();

builder.Services.AddRazorPages();


// IN-MEMORY CACHE
builder.Services.AddMemoryCache();


// SESSION CONFIGURATION
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);

    options.Cookie.HttpOnly = true;

    options.Cookie.IsEssential = true;
});


// SIGNALR SERVICE
builder.Services.AddSignalR();


// GENERIC REPOSITORY
builder.Services.AddScoped(
    typeof(IRepository<>),
    typeof(Repository<>));


// EXISTING REPOSITORIES
builder.Services.AddScoped<IListingRepository, ListingRepository>();

builder.Services.AddScoped<ICommunityRepository, CommunityRepository>();

builder.Services.AddScoped<IHomePostRepository, HomePostRepository>();

builder.Services.AddScoped<IChatRepository, ChatRepository>();


var app = builder.Build();


// ENSURE REQUIRED IDENTITY ROLES EXIST
using (var scope = app.Services.CreateScope())
{
    var roleManager =
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        scope.ServiceProvider.GetRequiredService<UserManager<User>>();

    if (!await roleManager.RoleExistsAsync("User"))
        await roleManager.CreateAsync(new IdentityRole("User"));

    if (!await roleManager.RoleExistsAsync("Admin"))
        await roleManager.CreateAsync(new IdentityRole("Admin"));

    var adminEmail =
        app.Configuration["THIRDSPACE_ADMIN_EMAIL"]
        ?? Environment.GetEnvironmentVariable("THIRDSPACE_ADMIN_EMAIL");

    if (!string.IsNullOrWhiteSpace(adminEmail))
    {
        var adminUser =
            await userManager.FindByEmailAsync(adminEmail.Trim());

        if (adminUser == null)
        {
            app.Logger.LogWarning(
                "THIRDSPACE_ADMIN_EMAIL did not match an existing account.");
        }
        else if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }
}


// CUSTOM REQUEST LOGGING MIDDLEWARE
app.UseMiddleware<RequestLoggingMiddleware>();


// ENVIRONMENT CONFIGURATION
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}


// HTTPS REDIRECTION
app.UseHttpsRedirection();


// STATIC FILES
app.UseStaticFiles();


// ROUTING
app.UseRouting();


// AUTHENTICATION
app.UseAuthentication();


// AUTHORIZATION
app.UseAuthorization();


// SESSION
app.UseSession();


// MVC ROUTES
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Admin}/{action=Dashboard}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");


// RAZOR PAGES
app.MapRazorPages();


// SIGNALR HUBS
app.MapHub<NotificationHub>("/notificationHub");

app.MapHub<ChatHub>("/chatHub");


// RUN APPLICATION
app.Run();

public partial class Program { }
