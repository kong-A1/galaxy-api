using galaxy_api.ExceptionHandlers;
using Microsoft.AspNetCore.Identity;
using galaxy_api.Entities;
using galaxy_api.Data.Seed;
using galaxy_api.Data;
using galaxy_api.Data.Interceptors;
using galaxy_api.Interfaces;
using galaxy_api.Services;
using Microsoft.EntityFrameworkCore;
using galaxy_api.Authorization;
using galaxy_api.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace galaxy_api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        // สร้าง response ของ error ทุกแบบ (ไม่เก็บข้อมูลต่อ request จึงเป็น singleton ได้
        // และต้องเป็น singleton เพราะ GlobalExceptionHandler ของ ASP.NET เป็น singleton)
        services.AddSingleton<ErrorHandling>();

        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IMasterMenusService, MasterMenusService>();
        services.AddScoped<IMasterDepartmentsService, MasterDepartmentsService>();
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

    // ตรวจ access token (JWT) และสิทธิ์: ทุก endpoint ต้อง login ยกเว้นที่ใส่ [AllowAnonymous]
    public static IServiceCollection AddAuth(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // ค่าเดียวกับที่ TokenService ใช้เซ็น token
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false; // คงชื่อ claim ตามที่ออกไว้ (sub, role, permission)
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });

        services.AddAuthorization(o =>
            o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();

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
