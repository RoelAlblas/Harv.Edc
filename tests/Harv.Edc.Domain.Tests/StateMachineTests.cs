using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Tests;

public sealed class StateMachineTests
{
    private static readonly StateMachine<State, Trigger, bool> Machine = new([
        new(State.Draft, Trigger.Submit, State.Review, ready => ready),
        new(State.Draft, Trigger.Cancel, State.Cancelled),
    ]);

    [Fact]
    public void Transition_ReturnsTargetWhenGuardSucceeds() =>
        Assert.Equal(State.Review, Machine.Transition(State.Draft, Trigger.Submit, true));

    [Fact]
    public void Transition_RejectsFailedGuard() =>
        Assert.Throws<DomainException>(() => Machine.Transition(State.Draft, Trigger.Submit, false));

    [Fact]
    public void Transition_RejectsUnknownTransition() =>
        Assert.Throws<DomainException>(() => Machine.Transition(State.Cancelled, Trigger.Submit, true));

    [Fact]
    public void Constructor_RejectsAmbiguousTransitions() =>
        Assert.Throws<ArgumentException>(() => new StateMachine<State, Trigger, bool>([
            new(State.Draft, Trigger.Cancel, State.Cancelled),
            new(State.Draft, Trigger.Cancel, State.Review),
        ]));

    private enum State { Draft, Review, Cancelled }
    private enum Trigger { Submit, Cancel }
}
