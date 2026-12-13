namespace Harv.Edc.Domain.Common;

public sealed class StateMachine<TState, TTrigger, TContext>
    where TState : notnull
    where TTrigger : notnull
{
    private readonly Dictionary<(TState State, TTrigger Trigger), StateTransition<TState, TTrigger, TContext>> _transitions;

    public StateMachine(IEnumerable<StateTransition<TState, TTrigger, TContext>> transitions)
    {
        ArgumentNullException.ThrowIfNull(transitions);
        _transitions = transitions.ToDictionary(transition => (transition.From, transition.Trigger));
    }

    public TState Transition(TState state, TTrigger trigger, TContext context)
    {
        if (!_transitions.TryGetValue((state, trigger), out var transition))
            throw new DomainException($"Transition '{trigger}' is not allowed from state '{state}'.");
        if (transition.Guard is not null && !transition.Guard(context))
            throw new DomainException($"The requirements for transition '{trigger}' are not met.");
        return transition.To;
    }
}
