using Content.Shared.FixedPoint;

namespace Content.Shared._HL.Body;

public abstract class SharedHLBloodstreamSystem : EntitySystem
{
    public virtual bool TryModifyBloodLevel(EntityUid uid, FixedPoint2 amount)
    {
        return false; // not predicted yet
    }

    public virtual FixedPoint2 TryGetMaxBloodVolume(EntityUid uid)
    {
        return FixedPoint2.Zero; // not predicted yet
    }

    public virtual float GetBloodLevelPercentage(EntityUid uid)
    {
        return 1; // not predicted yet
    }
}
