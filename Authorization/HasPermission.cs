using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace galaxy_api.Authorization;

// ใส่บน action: ต้อง login และต้องมีสิทธิ์นี้ (หรือเป็นผู้ดูแลสูงสุด) เช่น [HasPermission("role:read")]
// endpoint ที่ไม่ใส่อะไรเลยก็ต้อง login เหมือนกัน (ดู fallback policy ใน AddAuth) ยกเว้นที่ใส่ [AllowAnonymous]
public sealed class HasPermissionAttribute(string permission) : AuthorizeAttribute(Prefix + permission)
{
    public const string Prefix = "permission:";
}

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

// สร้าง policy จากชื่อสิทธิ์ใน attribute ให้เอง ไม่ต้องลงทะเบียนทีละสิทธิ์
public class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(HasPermissionAttribute.Prefix, StringComparison.Ordinal))
        {
            return await base.GetPolicyAsync(policyName);
        }

        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(policyName[HasPermissionAttribute.Prefix.Length..]))
            .Build();
    }
}

// ผ่านเมื่อ token มี claim super_admin หรือ claim permission ตรงกับสิทธิ์ที่ต้องการ
public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.HasClaim("super_admin", "true") || context.User.HasClaim("permission", requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
