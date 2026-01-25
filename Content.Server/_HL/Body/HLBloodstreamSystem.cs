using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._HL.Body;
using Content.Shared.FixedPoint;

namespace Content.Server._HL.Body;

public sealed class HLBloodstreamSystem : SharedHLBloodstreamSystem
{
    [Dependency] private readonly BloodstreamSystem _bloodstream = default!;

    private EntityQuery<BloodstreamComponent> _bloodstreamQuery;

    public override void Initialize()
    {
        base.Initialize();

        _bloodstreamQuery = GetEntityQuery<BloodstreamComponent>();
    }

    public override bool TryModifyBloodLevel(EntityUid uid, FixedPoint2 amount)
    {
        if (!_bloodstreamQuery.TryComp(uid, out var bloodstream))
            return false;

        return _bloodstream.TryModifyBloodLevel(uid, amount, bloodstream);
    }

    public override FixedPoint2 TryGetMaxBloodVolume(EntityUid uid)
    {
        if (!_bloodstreamQuery.TryComp(uid, out var bloodstream))
            return FixedPoint2.Zero;

        return bloodstream.BloodMaxVolume;
    }

    public override float GetBloodLevelPercentage(EntityUid uid)
    {
        if (!_bloodstreamQuery.TryComp(uid, out var bloodstream))
            return 1;

        return _bloodstream.GetBloodLevelPercentage(uid, bloodstream);
    }
}
