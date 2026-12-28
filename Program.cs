using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Task_5.Models;
using Task5.Data;
using Task5.repo;
using Task5.Servises;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // 1. Строка подключения и EF Core (PostgreSQL)
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        // 2. MVC-контроллеры и анти-CSRF
        builder.Services.AddControllersWithViews();
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
        });

        // 3. Cookie Authentication
        builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/Blocked";
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });

        builder.Services.AddAuthorization();

        // 4. Репозитории и сервисы
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<IEmailConfirmationRepository, EmailConfirmationRepository>();
        builder.Services.AddScoped<IUserActivityLogRepository, UserActivityLogRepository>();

        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IUserManagementService, UserManagementService>();
        builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
        builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
        builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();


        var app = builder.Build();

        // Apply database migrations
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
        }

        // 5. Pipeline
        if (app.Environment.IsDevelopment())
        {
            //app.UseExceptionHandler("/Home/Error");
            //app.UseHsts();

            app.Use(async (context, next) =>
            {
                context.Response.Headers.Append("Permissions-Policy", "unload=*");
                await next();
            });
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseAuthentication();

        // Проверка актуального статуса пользователя в БД на каждом запросе
        app.Use(async (context, next) =>
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var rawId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!long.TryParse(rawId, out var userId))
                {
                    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    context.Response.Redirect("/Account/Login");
                    return;
                }

                var db = context.RequestServices.GetRequiredService<AppDbContext>();
                var userState = await db.Users
                    .AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new { u.Status })
                    .FirstOrDefaultAsync(context.RequestAborted);

                if (userState is null || string.Equals(userState.Status, "blocked", StringComparison.OrdinalIgnoreCase))
                {
                    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                    var path = context.Request.Path;
                    if (!path.StartsWithSegments("/Account/Login", StringComparison.OrdinalIgnoreCase) &&
                        !path.StartsWithSegments("/Account/Blocked", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.Redirect(userState is null ? "/Account/Login" : "/Account/Blocked");
                        return;
                    }
                }
            }

            await next(context);
        });

        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Users}/{action=Index}/{id?}");

        app.Run();
    }
}

public sealed class AccountController(
    IAuthService authService,
    PasswordResetService passwordResetService) : Controller;


