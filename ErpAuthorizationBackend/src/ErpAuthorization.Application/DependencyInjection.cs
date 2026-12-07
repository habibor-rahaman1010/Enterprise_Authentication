using ErpAuthorization.Application.Features.AuditLogs;
using ErpAuthorization.Application.Features.Authentication;
using ErpAuthorization.Application.Features.Authorization;
using ErpAuthorization.Application.Features.Permissions;
using ErpAuthorization.Application.Features.RoleGroups;
using ErpAuthorization.Application.Features.Roles;
using ErpAuthorization.Application.Features.UserAssignments;
using ErpAuthorization.Application.Features.Users;
using Microsoft.Extensions.DependencyInjection;

namespace ErpAuthorization.Application;

public static class DependencyInjection
{
    /// <summary>Registers the use-case services of the application layer.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Authentication & authorization
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPermissionChecker, PermissionChecker>();
        services.AddScoped<IAbacEvaluator, AbacEvaluator>();

        // Management screens
        services.AddScoped<IPermissionCatalogService, PermissionCatalogService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IRoleGroupService, RoleGroupService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IUserAssignmentService, UserAssignmentService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        return services;
    }
}
