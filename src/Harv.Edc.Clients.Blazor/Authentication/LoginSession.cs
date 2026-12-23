using System.Text.Json;

namespace Harv.Edc.Clients.Blazor.Authentication;

public sealed class LoginSession : IDisposable
{
    private readonly object _sync = new();
    private readonly TimeProvider _clock;
    private string? _token;
    private DateTimeOffset _expiresAt;
    private bool _administrator;
    private HashSet<string> _permissions = [];
    private ITimer? _expiryTimer;
    private long _generation;

    public LoginSession(TimeProvider? clock = null) => _clock = clock ?? TimeProvider.System;

    public event Action? Changed;

    public SemaphoreSlim RefreshLock { get; } = new(1, 1);

    public bool IsAuthenticated => Token is not null;
    public bool IsAdministrator { get { lock (_sync) return _token is not null && _expiresAt > _clock.GetUtcNow() && _administrator; } }
    public string? Token { get { lock (_sync) return _expiresAt > _clock.GetUtcNow() ? _token : null; } }
    public long Version { get { lock (_sync) return _generation; } }

    public bool HasPermission(string permission)
    {
        lock (_sync)
        {
            if (_token is null || _expiresAt <= _clock.GetUtcNow()) return false;
            return _permissions.Contains(permission);
        }
    }

    public void SignIn(string token, int expiresInSeconds)
    {
        bool administrator;
        HashSet<string> permissions;
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(token);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expiresInSeconds);
            var parsed = JwtRoles.Parse(token);
            administrator = parsed.IsAdmin;
            permissions = parsed.Permissions;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or JsonException)
        {
            SignOut();
            throw new InvalidOperationException("The sign-in service returned an invalid token.");
        }

        lock (_sync)
        {
            _expiryTimer?.Dispose();
            _token = token;
            _administrator = administrator;
            _permissions = permissions;
            _expiresAt = _clock.GetUtcNow().AddSeconds(expiresInSeconds);
            var generation = ++_generation;
            _expiryTimer = _clock.CreateTimer(_ => Expire(generation), null, NextDelay(), Timeout.InfiniteTimeSpan);
        }
        Changed?.Invoke();
    }

    public void SignOut()
    {
        lock (_sync)
        {
            ++_generation;
            _expiryTimer?.Dispose();
            _expiryTimer = null;
            _token = null;
            _administrator = false;
            _permissions = [];
            _expiresAt = default;
        }
        Changed?.Invoke();
    }

    private TimeSpan NextDelay() => TimeSpan.FromTicks(Math.Min(Math.Max((_expiresAt - _clock.GetUtcNow()).Ticks, 0), TimeSpan.FromDays(1).Ticks));

    private void Expire(long generation)
    {
        lock (_sync)
        {
            if (generation != _generation || _token is null) return;
            if (_expiresAt > _clock.GetUtcNow())
            {
                _expiryTimer?.Change(NextDelay(), Timeout.InfiniteTimeSpan);
                return;
            }
            ++_generation;
            _expiryTimer?.Dispose();
            _expiryTimer = null;
            _token = null;
            _administrator = false;
            _permissions = [];
            _expiresAt = default;
        }
        Changed?.Invoke();
    }

    public void Dispose()
    {
        lock (_sync)
        {
            ++_generation;
            _expiryTimer?.Dispose();
            _expiryTimer = null;
            _token = null;
            _administrator = false;
            _permissions = [];
            _expiresAt = default;
            Changed = null;
        }
    }
}
