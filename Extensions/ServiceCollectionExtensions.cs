using galaxy_api.ExceptionHandlers;
using Microsoft.AspNetCore.Identity;
using galaxy_api.Entities;
using galaxy_api.Data.Seed;
using galaxy_api.Data;
using galaxy_api.Data.Interceptors;
using galaxy_api.Interfaces;
using galaxy_api.Services;
using Microsoft.EntityFrameworkCore;
using galaxy_api.Options;

namespace galaxy_api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddScoped<ICurrentUser, CurrentUser>();
        // สร้าง response ของ error ทุกแบบ (ไม่เก็บข้อมูลต่อ request จึงเป็น singleton ได้
        // และต้องเป็น singleton เพราะ GlobalExceptionHandler ของ ASP.NET เป็น singleton)
        services.AddSingleton<ErrorHandling>();

        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IMasterMenusService, MasterMenusService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton(TimeProvider.System);

        // hash รหัสผ่านด้วย PasswordHasher ของ ASP.NET Core Identity (PBKDF2)
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddDatabase(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<AuditInterceptor>();
        services.AddScoped<DatabaseSeeder>();

        services.AddDbContext<AppDbContext>((sp, o) =>
            o.UseNpgsql(configuration.GetConnectionString("Default"))
             .UseSnakeCaseNamingConvention()
             .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));

        return services;
    }
}
