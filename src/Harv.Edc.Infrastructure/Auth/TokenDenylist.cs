using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Common;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Infrastructure.Auth;

public sealed class TokenDenylist(EdcDbContext dbContext, IUnitOfWork unitOfWork) : ITokenDenylist
{
    public async Task RevokeAsync(string jti, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken = default)
    {
        if (await dbContext.RevokedTokens.AnyAsync(token => token.Jti == jti, cancellationToken))
            return;
        dbContext.RevokedTokens.Add(new RevokedToken(jti, expiresAtUtc));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default) =>
        dbContext.RevokedTokens.AsNoTracking().AnyAsync(token => token.Jti == jti, cancellationToken);
}
