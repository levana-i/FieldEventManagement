using Xunit;
using FieldEvents.Domain;

namespace FieldEvents.Domain.Tests;

public class EventStateMachineTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly Guid Technician = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Event NewEvent() =>
        new("Broken pole", "Pole leaning", "Phone", Guid.NewGuid().ToString(), "Main St 1", EventPriority.High, Now);

    // Builds an event in the requested status through valid transitions.
    private static Event EventIn(EventStatus status)
    {
        var e = NewEvent();
        switch (status)
        {
            case EventStatus.New: break;
            case EventStatus.Cancelled:
                e.ChangeStatus(EventStatus.Cancelled, User, UserRole.Dispatcher, Now); break;
            default:
                e.Assign(Technician, User, UserRole.Dispatcher, Now);
                if (status == EventStatus.Assigned) break;
                e.ChangeStatus(EventStatus.InProgress, Technician, UserRole.Technician, Now);
                if (status == EventStatus.WaitingForInformation)
                    e.ChangeStatus(EventStatus.WaitingForInformation, Technician, UserRole.Technician, Now);
                if (status == EventStatus.Closed)
                    e.ChangeStatus(EventStatus.Closed, Technician, UserRole.Technician, Now);
                break;
        }
        Assert.Equal(status, e.Status);
        return e;
    }

    public static TheoryData<EventStatus, EventStatus> ValidTransitions => new()
    {
        { EventStatus.New, EventStatus.Assigned },
        { EventStatus.New, EventStatus.Closed },
        { EventStatus.New, EventStatus.Cancelled },
        { EventStatus.Assigned, EventStatus.InProgress },
        { EventStatus.Assigned, EventStatus.Closed },
        { EventStatus.Assigned, EventStatus.Cancelled },
        { EventStatus.InProgress, EventStatus.WaitingForInformation },
        { EventStatus.InProgress, EventStatus.Closed },
        { EventStatus.InProgress, EventStatus.Cancelled },
        { EventStatus.WaitingForInformation, EventStatus.InProgress },
        { EventStatus.WaitingForInformation, EventStatus.Closed },
        { EventStatus.WaitingForInformation, EventStatus.Cancelled },
    };

    [Theory]
    [MemberData(nameof(ValidTransitions))]
    public void Dispatcher_can_perform_every_valid_transition(EventStatus from, EventStatus to)
    {
        var e = EventIn(from);

        if (to == EventStatus.Assigned) e.Assign(Technician, User, UserRole.Dispatcher, Now);
        else e.ChangeStatus(to, User, UserRole.Dispatcher, Now);

        Assert.Equal(to, e.Status);
    }

    [Fact]
    public void Every_status_pair_not_listed_as_valid_is_rejected()
    {
        var valid = ValidTransitions.Select(d => ((EventStatus)d[0], (EventStatus)d[1])).ToHashSet();

        foreach (var from in Enum.GetValues<EventStatus>())
            foreach (var to in Enum.GetValues<EventStatus>())
                Assert.Equal(valid.Contains((from, to)), EventStateMachine.IsTransitionAllowed(from, to));
    }

    [Theory]
    [InlineData(EventStatus.New, EventStatus.InProgress)]
    [InlineData(EventStatus.New, EventStatus.WaitingForInformation)]
    [InlineData(EventStatus.Assigned, EventStatus.WaitingForInformation)]
    [InlineData(EventStatus.Assigned, EventStatus.New)]
    [InlineData(EventStatus.InProgress, EventStatus.New)]
    [InlineData(EventStatus.InProgress, EventStatus.Assigned)]
    public void Invalid_transition_throws_and_leaves_event_unchanged(EventStatus from, EventStatus to)
    {
        var e = EventIn(from);
        var historyCount = e.StatusHistory.Count;

        Assert.Throws<InvalidOperationException>(() => e.ChangeStatus(to, User, UserRole.Dispatcher, Now));

        Assert.Equal(from, e.Status);
        Assert.Equal(historyCount, e.StatusHistory.Count);
    }

    [Theory]
    [InlineData(EventStatus.Closed)]
    [InlineData(EventStatus.Cancelled)]
    public void Closed_and_cancelled_are_final(EventStatus final)
    {
        var e = EventIn(final);

        foreach (var to in Enum.GetValues<EventStatus>().Where(s => s != EventStatus.Assigned))
            Assert.Throws<InvalidOperationException>(() => e.ChangeStatus(to, User, UserRole.Dispatcher, Now));
        Assert.Throws<InvalidOperationException>(() => e.Assign(Technician, User, UserRole.Dispatcher, Now));
    }

    [Theory]
    [InlineData(EventStatus.Closed)]
    [InlineData(EventStatus.Cancelled)]
    public void Cancellation_is_not_allowed_after_closed_or_cancelled(EventStatus final)
    {
        var e = EventIn(final);

        Assert.Throws<InvalidOperationException>(() =>
            e.ChangeStatus(EventStatus.Cancelled, User, UserRole.Dispatcher, Now));
    }

    [Theory]
    [InlineData(EventStatus.New)]
    [InlineData(EventStatus.Assigned)]
    [InlineData(EventStatus.InProgress)]
    [InlineData(EventStatus.WaitingForInformation)]
    public void Dispatcher_can_close_any_active_event(EventStatus from)
    {
        var e = EventIn(from);

        e.ChangeStatus(EventStatus.Closed, User, UserRole.Dispatcher, Now);

        Assert.Equal(EventStatus.Closed, e.Status);
    }

    [Theory]
    [InlineData(EventStatus.InProgress)]
    [InlineData(EventStatus.WaitingForInformation)]
    public void Technician_can_close_event_in_treatment_state(EventStatus from)
    {
        var e = EventIn(from);

        e.ChangeStatus(EventStatus.Closed, Technician, UserRole.Technician, Now);

        Assert.Equal(EventStatus.Closed, e.Status);
    }

    [Theory]
    [InlineData(EventStatus.New)]
    [InlineData(EventStatus.Assigned)]
    public void Technician_cannot_close_event_outside_treatment_states(EventStatus from)
    {
        var e = EventIn(from);

        Assert.Throws<UnauthorizedAccessException>(() =>
            e.ChangeStatus(EventStatus.Closed, User, UserRole.Technician, Now));
        Assert.Equal(from, e.Status);
    }

    [Fact]
    public void Every_status_change_is_recorded()
    {
        var dispatcher = Guid.NewGuid();
        var technician = Technician;
        var t1 = Now.AddMinutes(1);
        var t2 = Now.AddMinutes(2);
        var e = NewEvent();

        e.Assign(Technician, dispatcher, UserRole.Dispatcher, t1);
        e.ChangeStatus(EventStatus.InProgress, technician, UserRole.Technician, t2);

        Assert.Equal(Technician, e.AssignedTechnicianId);
        Assert.Collection(e.StatusHistory,
            c => Assert.Equal(new StatusChange(EventStatus.New, EventStatus.Assigned, t1, dispatcher), c),
            c => Assert.Equal(new StatusChange(EventStatus.Assigned, EventStatus.InProgress, t2, technician), c));
    }

    [Theory]
    [InlineData(null, "ext-1")]
    [InlineData("", "ext-1")]
    [InlineData(" ", "ext-1")]
    [InlineData("Phone", null)]
    [InlineData("Phone", "")]
    [InlineData("Phone", "  ")]
    public void Event_requires_source_and_external_id(string? source, string? externalId)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new Event("Title", "Desc", source!, externalId!, "Loc", EventPriority.Low, Now));
    }

    [Fact]
    public void New_event_starts_as_New_without_technician_or_history()
    {
        var e = NewEvent();

        Assert.Equal(EventStatus.New, e.Status);
        Assert.Null(e.AssignedTechnicianId);
        Assert.Empty(e.StatusHistory);
    }

    private static readonly Guid OtherTechnician = Guid.NewGuid();

    [Fact]
    public void Dispatcher_can_reassign_and_status_stays_Assigned()
    {
        var e = EventIn(EventStatus.Assigned);
        var historyCount = e.StatusHistory.Count;

        e.Reassign(OtherTechnician, User, UserRole.Dispatcher, Now);

        Assert.Equal(OtherTechnician, e.AssignedTechnicianId);
        Assert.Equal(EventStatus.Assigned, e.Status);
        Assert.Equal(historyCount, e.StatusHistory.Count);
    }

    [Fact]
    public void Reassignment_is_recorded_in_history()
    {
        var dispatcher = Guid.NewGuid();
        var third = Guid.NewGuid();
        var t1 = Now.AddMinutes(1);
        var t2 = Now.AddMinutes(2);
        var e = EventIn(EventStatus.Assigned);

        e.Reassign(OtherTechnician, dispatcher, UserRole.Dispatcher, t1);
        e.Reassign(third, dispatcher, UserRole.Dispatcher, t2);

        Assert.Collection(e.ReassignmentHistory,
            r => Assert.Equal(new Reassignment(Technician, OtherTechnician, t1, dispatcher), r),
            r => Assert.Equal(new Reassignment(OtherTechnician, third, t2, dispatcher), r));
    }

    [Fact]
    public void Technician_cannot_reassign()
    {
        var e = EventIn(EventStatus.Assigned);

        Assert.Throws<UnauthorizedAccessException>(() =>
            e.Reassign(OtherTechnician, User, UserRole.Technician, Now));

        Assert.Equal(Technician, e.AssignedTechnicianId);
        Assert.Empty(e.ReassignmentHistory);
    }

    [Fact]
    public void Technician_cannot_assign()
    {
        var e = NewEvent();

        Assert.Throws<UnauthorizedAccessException>(() =>
            e.Assign(Technician, User, UserRole.Technician, Now));

        Assert.Equal(EventStatus.New, e.Status);
        Assert.Null(e.AssignedTechnicianId);
        Assert.Empty(e.StatusHistory);
    }

    [Theory]
    [InlineData(EventStatus.New)]
    [InlineData(EventStatus.InProgress)]
    [InlineData(EventStatus.WaitingForInformation)]
    [InlineData(EventStatus.Closed)]
    [InlineData(EventStatus.Cancelled)]
    public void Reassign_is_rejected_unless_event_is_Assigned(EventStatus status)
    {
        var e = EventIn(status);

        Assert.Throws<InvalidOperationException>(() =>
            e.Reassign(OtherTechnician, User, UserRole.Dispatcher, Now));

        Assert.Empty(e.ReassignmentHistory);
    }

    [Fact]
    public void Reassign_to_same_or_empty_technician_is_rejected()
    {
        var e = EventIn(EventStatus.Assigned);

        Assert.Throws<InvalidOperationException>(() =>
            e.Reassign(Technician, User, UserRole.Dispatcher, Now));
        Assert.Throws<ArgumentException>(() =>
            e.Reassign(Guid.Empty, User, UserRole.Dispatcher, Now));

        Assert.Equal(Technician, e.AssignedTechnicianId);
        Assert.Empty(e.ReassignmentHistory);
    }

    [Fact]
    public void Assign_with_empty_technician_or_already_assigned_event_is_rejected()
    {
        var e = NewEvent();
        Assert.Throws<ArgumentException>(() =>
            e.Assign(Guid.Empty, User, UserRole.Dispatcher, Now));
        Assert.Equal(EventStatus.New, e.Status);

        var assigned = EventIn(EventStatus.Assigned);
        Assert.Throws<InvalidOperationException>(() =>
            assigned.Assign(OtherTechnician, User, UserRole.Dispatcher, Now));
        Assert.Equal(Technician, assigned.AssignedTechnicianId);
    }

    [Theory]
    [InlineData(EventStatus.New)]
    [InlineData(EventStatus.Assigned)]
    [InlineData(EventStatus.InProgress)]
    [InlineData(EventStatus.WaitingForInformation)]
    public void Technician_cannot_cancel(EventStatus from)
    {
        var e = EventIn(from);

        Assert.Throws<UnauthorizedAccessException>(() =>
            e.ChangeStatus(EventStatus.Cancelled, Technician, UserRole.Technician, Now));
        Assert.Equal(from, e.Status);
    }

    [Theory]
    [InlineData(EventStatus.Assigned, EventStatus.InProgress)]
    [InlineData(EventStatus.InProgress, EventStatus.WaitingForInformation)]
    [InlineData(EventStatus.InProgress, EventStatus.Closed)]
    public void Technician_cannot_change_status_of_another_technicians_event(EventStatus from, EventStatus to)
    {
        var e = EventIn(from);
        var historyCount = e.StatusHistory.Count;

        Assert.Throws<UnauthorizedAccessException>(() =>
            e.ChangeStatus(to, OtherTechnician, UserRole.Technician, Now));
        Assert.Equal(from, e.Status);
        Assert.Equal(historyCount, e.StatusHistory.Count);
    }

    [Fact]
    public void Technician_can_start_and_close_own_event()
    {
        var e = EventIn(EventStatus.Assigned);

        e.ChangeStatus(EventStatus.InProgress, Technician, UserRole.Technician, Now);
        e.ChangeStatus(EventStatus.Closed, Technician, UserRole.Technician, Now);

        Assert.Equal(EventStatus.Closed, e.Status);
        Assert.All(e.StatusHistory.Skip(1), c => Assert.Equal(Technician, c.ChangedByUserId));
    }

    [Theory]
    [InlineData(EventStatus.New)]
    [InlineData(EventStatus.Assigned)]
    [InlineData(EventStatus.InProgress)]
    [InlineData(EventStatus.WaitingForInformation)]
    public void Dispatcher_can_cancel_any_active_event(EventStatus from)
    {
        var e = EventIn(from);

        e.ChangeStatus(EventStatus.Cancelled, User, UserRole.Dispatcher, Now);

        Assert.Equal(EventStatus.Cancelled, e.Status);
    }
}
