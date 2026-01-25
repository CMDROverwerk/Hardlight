using Content.Shared.Damage;
using Content.Shared.Mobs.Components;
using Content.Shared._HL.Body;
using Robust.Shared.Timing;
using Robust.Shared.Network;

namespace Content.Shared._HL.Damage;

public sealed class HLBloodLevelPassiveDamageSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedHLBloodstreamSystem _hlBloodstream = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HLBloodLevelPassiveDamageComponent, MapInitEvent>(OnPendingMapInit);
    }

    private void OnPendingMapInit(Entity<HLBloodLevelPassiveDamageComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextDamage = _timing.CurTime + ent.Comp.Interval;
        Dirty(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var curTime = _timing.CurTime;

        // Go through every entity with the component
        var query = EntityQueryEnumerator<HLBloodLevelPassiveDamageComponent, DamageableComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out var comp, out var damage, out var mobState))
        {
            // Make sure they're up for a damage tick
            if (comp.NextDamage > curTime)
                continue;

            if (comp.MaximumDamage != 0 && damage.TotalDamage >= comp.MaximumDamage)
                continue;

            if (damage.TotalDamage < comp.MinimumDamage)
                continue;

            // Set the next time they can take damage
            comp.NextDamage = curTime + comp.Interval;

            // Proceed
            foreach (var allowedState in comp.AllowedStates)
            {
                if (allowedState != mobState.CurrentState)
                    continue;

                var bloodLevelPercentage = _hlBloodstream.GetBloodLevelPercentage(uid);

                // For example, 10% blood level would muliply damage by the BloodLevelDamageMultiplier to the power of 9
                var power = (1 - bloodLevelPercentage) / 1 * 10;
                var multiplier = MathF.Pow(comp.BloodLevelDamageMultiplier, power);
                var damageToGive = comp.Damage * multiplier;

                _damageable.TryChangeDamage(uid, damageToGive, true, false, damage);
                _hlBloodstream.TryModifyBloodLevel(uid, -comp.BloodLevelDecrease);
                break;
            }
        }
    }
}
