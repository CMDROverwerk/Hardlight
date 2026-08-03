#region HardLight

using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects;

namespace Content.Server.EntityEffects.Effects;

/// <summary>
/// Restores the entity's blood to its original reagent type.
/// Used by the Abyssal Cleansing Serum to restore corrupted blood to the patient's original blood type.
/// </summary>
public sealed partial class RestoreBloodReagentSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ExecuteEntityEffectEvent<RestoreBloodReagent>>(OnExecute);
    }

    private void OnExecute(ref ExecuteEntityEffectEvent<RestoreBloodReagent> args)
    {
        if (TryComp<BloodstreamComponent>(args.Args.TargetEntity, out var bloodstream))
        {
            // Only restore if there's an original blood type stored and it's different from current
            if (bloodstream.OriginalBloodReagent != null &&
                bloodstream.BloodReagent != bloodstream.OriginalBloodReagent)
            {
                var sys = EntityManager.System<BloodstreamSystem>();
                sys.ChangeBloodReagent(args.Args.TargetEntity, bloodstream.OriginalBloodReagent.Value, bloodstream);

                // Use system method to clear the original blood reagent
                sys.ClearOriginalBloodReagent(args.Args.TargetEntity, bloodstream);

                // Remove any blood modification tracker since we're actively purifying
                RemComp<BloodModificationTrackerComponent>(args.Args.TargetEntity);
            }
        }
    }
}
#endregion
