
using ThirdSpace.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;
using ThirdSpace.Models;
using ThirdSpace.Repositories;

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
.AddEntityFrameworkStores<ApplicationDbContext>();


builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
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


app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.UseSession();


// MVC ROUTES
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");


// RAZOR PAGES
app.MapRazorPages();


// SIGNALR HUBS
app.MapHub<NotificationHub>("/notificationHub");

app.MapHub<ChatHub>("/chatHub");


app.Run();
