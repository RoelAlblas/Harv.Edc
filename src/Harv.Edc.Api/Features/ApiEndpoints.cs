using Harv.Edc.Api.Features.Approvals;
using Harv.Edc.Api.Features.Auth.IssueToken;
using Harv.Edc.Api.Features.Auth.PasswordAuth;
using Harv.Edc.Api.Features.Auth.RequestLoginLink;
using Harv.Edc.Api.Features.Authorization;
using Harv.Edc.Api.Features.Distributions;
using Harv.Edc.Api.Features.Documents;
using Harv.Edc.Api.Features.Employees;
using Harv.Edc.Api.Features.Audit;
using Harv.Edc.Api.Features.Projects;
using Harv.Edc.Api.Features.Reviews;
using Harv.Edc.Api.Features.Revisions;
using Harv.Edc.Api.Features.Settings;
using Harv.Edc.Api.Features.Users;

namespace Harv.Edc.Api.Features;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder routes)
    {
        var auth = routes.MapGroup("/api/auth").WithTags("Auth").AllowAnonymous();
        RequestLoginLinkEndpoint.Map(auth).RequireRateLimiting("login-link");
        IssueTokenEndpoint.Map(auth).RequireRateLimiting("token-exchange");
        PasswordAuthEndpoints.Map(auth);
        PasswordAuthEndpoints.MapMethods(routes);

        var projects = routes.MapGroup("/api/projects")
            .WithTags("Projects")
            .RequireAuthorization();
        ProjectEndpoints.Map(projects);

        var approvalRoutes = routes.MapGroup("/api/approval-routes")
            .WithTags("Approval routes")
            .RequireAuthorization();
        ApprovalRouteEndpoints.Map(projects, approvalRoutes);

        var documents = routes.MapGroup("/api/documents")
            .WithTags("Documents")
            .RequireAuthorization();
        DocumentEndpoints.Map(documents);
        ReviewEndpoints.Map(documents);
        ApprovalWorkflowEndpoints.Map(documents);

        var revisions = routes.MapGroup("/api/revisions")
            .WithTags("Revisions")
            .RequireAuthorization();
        RevisionEndpoints.Map(revisions);
        DistributionEndpoints.MapRevisionRoutes(revisions);

        var distributions = routes.MapGroup("/api/distributions")
            .WithTags("Distributions")
            .RequireAuthorization();
        DistributionEndpoints.Map(distributions);

        var audit = routes.MapGroup("/api/audit")
            .WithTags("Audit")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        AuditEndpoints.Map(audit);

        UserEndpoints.MapSelfService(routes);
        EmployeeEndpoints.MapLookup(routes);
        var users = routes.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        UserEndpoints.Map(users);

        var employees = routes.MapGroup("/api/employees")
            .WithTags("Employees")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        EmployeeEndpoints.Map(employees);

        var roles = routes.MapGroup("/api/roles")
            .WithTags("Roles")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var permissions = routes.MapGroup("/api/permissions")
            .WithTags("Permissions")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var rolePermissions = routes.MapGroup("/api/role-permissions")
            .WithTags("Role permissions")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        var userRoles = routes.MapGroup("/api/user-roles")
            .WithTags("User roles")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        AuthorizationEndpoints.Map(roles, permissions, rolePermissions, userRoles);
        SettingsEndpoints.Map(routes);

        return routes;
    }
}
