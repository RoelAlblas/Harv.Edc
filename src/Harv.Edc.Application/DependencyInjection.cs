using System.Reflection;
using FluentValidation;
using Harv.Edc.BuildingBlocks;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Approvals;
using Harv.Edc.Application.Auth;
using Harv.Edc.Application.Authorization;
using Harv.Edc.Application.Distributions;
using Harv.Edc.Application.Documents;
using Harv.Edc.Application.Employees;
using Harv.Edc.Application.Projects;
using Harv.Edc.Application.Reviews;
using Harv.Edc.Application.Revisions;
using Harv.Edc.Application.Settings;
using Harv.Edc.Application.Users;
using Harv.Edc.Application.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IValidator<RequestLoginLinkInput>, RequestLoginLinkInputValidator>();
        services.AddScoped<IValidator<TokenRequest>, TokenRequestValidator>();
        services.AddScoped<IValidator<PasswordSignInInput>, PasswordSignInInputValidator>();
        services.AddScoped<IValidator<TwoFactorSignInInput>, TwoFactorSignInInputValidator>();
        services.AddScoped<IValidator<RequestPasswordResetInput>, RequestPasswordResetInputValidator>();
        services.AddScoped<IValidator<ResetPasswordInput>, ResetPasswordInputValidator>();
        services.AddScoped<IValidator<ChangePasswordInput>, ChangePasswordInputValidator>();
        services.AddScoped<IValidator<BeginTwoFactorSetupInput>, BeginTwoFactorSetupInputValidator>();
        services.AddScoped<IValidator<ConfirmTwoFactorSetupInput>, ConfirmTwoFactorSetupInputValidator>();
        services.AddScoped<IValidator<DisableTwoFactorInput>, DisableTwoFactorInputValidator>();
        services.AddScoped<IValidator<CreateProjectInput>, CreateProjectInputValidator>();
        services.AddScoped<IValidator<PatchProjectInput>, PatchProjectInputValidator>();
        services.AddScoped<IValidator<CreateEmployeeInput>, CreateEmployeeInputValidator>();
        services.AddScoped<IValidator<UpdateEmployeeInput>, UpdateEmployeeInputValidator>();
        services.AddScoped<IValidator<CreateDocumentInput>, CreateDocumentInputValidator>();
        services.AddScoped<IValidator<PatchDocumentInput>, PatchDocumentInputValidator>();
        services.AddScoped<IValidator<StartReviewInput>, StartReviewInputValidator>();
        services.AddScoped<IReviewSubject, RevisionReviewSubject>();
        services.AddScoped<IValidator<CreateApprovalRouteInput>, CreateApprovalRouteInputValidator>();
        services.AddScoped<IValidator<UpdateApprovalRouteInput>, UpdateApprovalRouteInputValidator>();
        services.AddScoped<IValidator<StartApprovalWorkflowInput>, StartApprovalWorkflowInputValidator>();
        services.AddScoped<IValidator<AddReviewCommentInput>, AddReviewCommentInputValidator>();
        services.AddScoped<IValidator<CloseReviewCommentInput>, CloseReviewCommentInputValidator>();
        services.AddScoped<IValidator<SubmitReviewDecisionInput>, SubmitReviewDecisionInputValidator>();
        services.AddScoped<IValidator<CreateRevisionInput>, CreateRevisionInputValidator>();
        services.AddScoped<IValidator<PatchRevisionInput>, PatchRevisionInputValidator>();
        services.AddScoped<IValidator<ReleaseRevisionInput>, ReleaseRevisionInputValidator>();
        services.AddScoped<IValidator<ObsoleteRevisionInput>, ObsoleteRevisionInputValidator>();
        services.AddScoped<IValidator<ArchiveRevisionInput>, ArchiveRevisionInputValidator>();
        services.AddScoped<IValidator<CancelRevisionInput>, CancelRevisionInputValidator>();
        services.AddScoped<IValidator<CreateDistributionInput>, CreateDistributionInputValidator>();
        services.AddScoped<IValidator<CreatePermissionInput>, CreatePermissionInputValidator>();
        services.AddScoped<IValidator<UpdatePermissionInput>, UpdatePermissionInputValidator>();
        services.AddScoped<IValidator<CreateRoleInput>, CreateRoleInputValidator>();
        services.AddScoped<IValidator<UpdateRoleInput>, UpdateRoleInputValidator>();
        services.AddScoped<IValidator<CreateRolePermissionInput>, CreateRolePermissionInputValidator>();
        services.AddScoped<IValidator<UpdateRolePermissionInput>, UpdateRolePermissionInputValidator>();
        services.AddScoped<IValidator<CreateUserRoleInput>, CreateUserRoleInputValidator>();
        services.AddScoped<IValidator<UpdateUserRoleInput>, UpdateUserRoleInputValidator>();
        services.AddScoped<IValidator<CreateUserInput>, CreateUserInputValidator>();
        services.AddScoped<IValidator<UpdateUserInput>, UpdateUserInputValidator>();
        services.AddScoped<IValidator<ListUsersInput>, ListUsersInputValidator>();
        services.AddScoped<IValidator<ListDocumentsInput>, ListDocumentsInputValidator>();
        services.AddScoped<IValidator<ListRolesInput>, ListRolesInputValidator>();
        services.AddScoped<IValidator<ListPermissionsInput>, ListPermissionsInputValidator>();
        services.AddScoped<IValidator<ListUserRolesInput>, PagedInputValidator<ListUserRolesInput>>();
        services.AddScoped<IValidator<ListRolePermissionsInput>, PagedInputValidator<ListRolePermissionsInput>>();
        services.AddScoped<IValidator<UpdateCompanySettingsInput>, UpdateCompanySettingsValidator>();
        services.AddScoped<IValidator<UpdateSiteSettingsInput>, UpdateSiteSettingsValidator>();
        services.AddRequestHandlersFromAssembly(Assembly.GetExecutingAssembly());

        return services;
    }
}
