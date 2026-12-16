using Harv.Edc.Clients.Blazor.Users;

namespace Harv.Edc.Clients.Blazor.Authentication;

public sealed class SetupState(AuthClient auth, UsersClient users)
{
    private bool _loaded;
    private UserRow? _user;
    private AuthClient.AuthMethods? _methods;

    public bool NeedsPasswordSetup =>
        _loaded && _methods is { Password: true } && _user is { HasPassword: false };

    public bool NeedsTwoFactorSetup =>
        _loaded && _methods is { TwoFactor: true } && _user is { HasPassword: true, TwoFactorEnabled: false };

    public bool IsLoading => !_loaded;

    public event Action? Changed;

    public void Reset()
    {
        _loaded = false;
        _user = null;
        _methods = null;
    }

    public async Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        Reset();
        await EnsureLoadedAsync(cancellationToken);
    }

    public async Task EnsureLoadedAsync(CancellationToken cancellationToken = default)
    {
        if (_loaded)
            return;
        try
        {
            _methods = await auth.GetMethodsAsync(cancellationToken);
            _user = await users.GetMeAsync(cancellationToken);
        }
        catch (HttpRequestException)
        {
            // On failure, do not block the app — requirements are treated as satisfied.
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Same as above: unreachable auth check must not lock users out.
        }
        _loaded = true;
        Changed?.Invoke();
    }
}
