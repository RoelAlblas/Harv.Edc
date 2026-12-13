namespace Harv.Edc.Domain.Common;

public sealed record StateTransition<TState, TTrigger, TContext>(
    TState From,
    TTrigger Trigger,
    TState To,
    Func<TContext, bool>? Guard = null)
    where TState : notnull
    where TTrigger : notnull;
