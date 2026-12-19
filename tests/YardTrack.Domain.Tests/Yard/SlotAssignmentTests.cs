using YardTrack.Domain.Yard;

namespace YardTrack.Domain.Tests.Yard;

public class SlotAssignmentTests
{
    private static readonly DateTimeOffset Assigned = new(2026, 12, 19, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Start_IsCurrent()
    {
        var assignment = SlotAssignment.Start(vehicleId: 7, yardSlotId: 3, Assigned);

        Assert.Equal(7, assignment.VehicleId);
        Assert.Equal(3, assignment.YardSlotId);
        Assert.Equal(Assigned, assignment.AssignedAt);
        Assert.Null(assignment.ReleasedAt);
        Assert.True(assignment.IsCurrent);
    }

    [Fact]
    public void Release_SetsReleaseTimeAndIsNoLongerCurrent()
    {
        var assignment = SlotAssignment.Start(7, 3, Assigned);
        var released = Assigned.AddHours(2);

        assignment.Release(released);

        Assert.Equal(released, assignment.ReleasedAt);
        Assert.False(assignment.IsCurrent);
    }

    [Fact]
    public void Release_AtTheSameMomentAsAssigned_IsAccepted()
    {
        var assignment = SlotAssignment.Start(7, 3, Assigned);

        assignment.Release(Assigned);

        Assert.Equal(Assigned, assignment.ReleasedAt);
    }

    [Fact]
    public void Release_OneTickBeforeAssigned_ThrowsAndStaysCurrent()
    {
        var assignment = SlotAssignment.Start(7, 3, Assigned);

        Assert.Throws<InvalidOperationException>(() => assignment.Release(Assigned.AddTicks(-1)));
        Assert.True(assignment.IsCurrent);
    }

    [Fact]
    public void Release_Twice_ThrowsAndKeepsFirstTime()
    {
        var assignment = SlotAssignment.Start(7, 3, Assigned);
        var first = Assigned.AddHours(1);
        assignment.Release(first);

        Assert.Throws<InvalidOperationException>(() => assignment.Release(Assigned.AddHours(2)));
        Assert.Equal(first, assignment.ReleasedAt);
    }

    [Fact]
    public void YardSlot_Label_IsRowAndNumber()
    {
        Assert.Equal("B10", new YardSlot("B", 10).Label);
    }
}
