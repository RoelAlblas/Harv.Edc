using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Administration;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Users;

public sealed class DeleteUserHandler(
    IRepository<User> users,
    IRepository<UserRole> assignments,
    IRepository<Role> roles,
    IRepository<Employee> employees,
    IRepository<PasswordResetToken> resetTokens,
    IRepository<LoginLinkToken> loginTokens,
    IRepository<TwoFactorChallenge> challenges,
    IRepository<UserRecoveryCode> recoveryCodes,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteUserInput, Result<DeleteUserResult>>
{
    public Task<Result<DeleteUserResult>> HandleAsync(DeleteUserInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteUserResult>(async () =>
        {
            var user = await users.GetByIdAsync(input.Id, cancellationToken);
            if (user is null)
                return new Error.NotFound();

            if (await EmployeeLookup.FindByUserAsync(employees, user.Id, cancellationToken) is { } employee)
                return new Error.DomainRuleViolation($"User is linked to employee {employee.EmployeeNumber}. Unlink the employee before deleting the user.");

            await AdministrationChecks.AdministratorDeletionAllowedAsync(users, assignments, roles, user.Id, cancellationToken);

            foreach (var assignment in await assignments.FindAsync(new UserRolesByUserSpecification(user.Id), cancellationToken))
            {
                assignment.Unassign();
                await assignments.DeleteAsync(assignment.Id, cancellationToken);
            }

            await DeleteAllAsync(resetTokens, new PasswordResetTokensByUserSpecification(user.Id), cancellationToken);
            await DeleteAllAsync(loginTokens, new LoginLinkTokensByUserSpecification(user.Id), cancellationToken);
            await DeleteAllAsync(challenges, new TwoFactorChallengesByUserSpecification(user.Id), cancellationToken);
            await DeleteAllAsync(recoveryCodes, new UserRecoveryCodesByUserSpecification(user.Id), cancellationToken);

            user.MarkDeleted();
            if (!await users.DeleteAsync(user.Id, cancellationToken))
                return new Error.NotFound();

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteUserResult>.Ok(new DeleteUserResult(input.Id));
        });

    private static async Task DeleteAllAsync<T>(IRepository<T> repository, ISpecification<T> specification, CancellationToken cancellationToken)
        where T : Entity
    {
        foreach (var entity in await repository.FindAsync(specification, cancellationToken))
            await repository.DeleteAsync(entity.Id, cancellationToken);
    }
}
