using System.Security.Cryptography;
using System.Text;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Harv.Edc.Infrastructure.Auth;

public sealed class RefreshTokenService(
    EdcDbContext dbContext,
    ITokenIssuer tokenIssuer,
    IConfiguration configuration,
    IUnitOfWork unitOfWork) : IRefreshTokenService
{
    private static string NewRawToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static string Hash(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    private TimeSpan Lifetime =>
        int.TryParse(configuration["Jwt:RefreshExpiryMinutes"], out var minutes) && minutes > 0
            ? TimeSpan.FromMinutes(minutes)
            : TimeSpan.FromHours(24);

    public async Task<RefreshGrant> IssueAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var raw = NewRawToken();
        var expiresAt = DateTimeOffset.UtcNow.Add(Lifetime);
        dbContext.RefreshTokens.Add(new RefreshToken(userId, Guid.NewGuid(), Hash(raw), expiresAt));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new RefreshGrant(raw, expiresAt);
    }

    public async Task<RefreshOutcome?> RefreshAsync(string rawToken, CancellationToken cancellationToken = default)
    {
        var tokenHash = Hash(rawToken);
        var stored = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);
        if (stored is null || stored.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            return null;

        if (stored.IsRevoked)
        {
            // A rotated token presented again signals theft: kill the family.
            if (stored.WasRotated)
            {
                var family = await dbContext.RefreshTokens
                    .Where(candidate => candidate.FamilyId == stored.FamilyId && candidate.RevokedAtUtc == null)
                    .ToListAsync(cancellationToken);
                foreach (var member in family)
                    member.Revoke();
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            return null;
        }

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == stored.UserId && candidate.IsActive, cancellationToken);
        if (user is null)
            return null;

        var raw = NewRawToken();
        var replacement = new RefreshToken(user.Id, stored.FamilyId, Hash(raw), stored.ExpiresAtUtc);
        dbContext.RefreshTokens.Add(replacement);
        stored.Rotate(replacement.Id);

        var roles = await (
            from assignment in dbContext.UserRoles
            join role in dbContext.Roles on assignment.RoleId equals role.Id
            where assignment.UserId == user.Id
            select role.Name).ToArrayAsync(cancellationToken);

        var permissions = await (
            from userRole in dbContext.UserRoles
            join rolePermission in dbContext.RolePermissions on userRole.RoleId equals rolePermission.RoleId
            join permission in dbContext.Permissions on rolePermission.PermissionId equals permission.Id
            where userRole.UserId == user.Id
            select permission.Key).ToArrayAsync(cancellationToken);

        var accessToken = await tokenIssuer.CreateTokenAsync(user.Id, user.Username, user.Email, roles, permissions, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new RefreshOutcome(accessToken, new RefreshGrant(raw, stored.ExpiresAtUtc));
    }

    public async Task RevokeAsync(string rawToken, CancellationToken cancellationToken = default)
    {
        var stored = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == Hash(rawToken), cancellationToken);
        if (stored is null)
            return;

        stored.Revoke();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
