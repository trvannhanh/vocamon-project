using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Policies;

public sealed class UserGymProgressUnlockTests
{
    [Fact]
    public void RecordUnlock_PreservesFirstEvidenceAndRejectsReplayMutation()
    {
        var progress = new UserGymProgress { UserId = 1, GymLeaderId = 2 };
        var eventId = Guid.NewGuid();
        var atUtc = new DateTime(2026, 9, 7, 8, 0, 0, DateTimeKind.Utc);
        progress.RecordUnlock(eventId, atUtc, RoomUnlockTriggerSources.LevelUp,
            RoomUnlockPolicy.ContractVersion, "{}");

        var replay = () => progress.RecordUnlock(Guid.NewGuid(), atUtc.AddMinutes(1),
            RoomUnlockTriggerSources.AdminOverride, RoomUnlockPolicy.ContractVersion, "{}");

        Assert.Equal(GymStatus.Unlocked, progress.Status);
        Assert.Equal(eventId, progress.UnlockEventId);
        Assert.Throws<InvalidOperationException>(replay);
        Assert.Equal(RoomUnlockTriggerSources.LevelUp, progress.UnlockTriggerSource);
    }
}
