using Content.Server.Traits.Assorted;
using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects; // HardLight

namespace Content.Server._CD.EntityEffects.Effects;

#region HardLight-edit start
public sealed partial class ResetParacusiaSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ExecuteEntityEffectEvent<ResetParacusia>>(OnExecute);
    }

    private void OnExecute(ref ExecuteEntityEffectEvent<ResetParacusia> args)
    {
        if (args.Args is EntityEffectReagentArgs reagentArgs)
        {
            if (reagentArgs.Scale.Float() != 1f)
                return;
        }

        EntityManager.System<ParacusiaSystem>()
            .SetIncidentDelay(args.Args.TargetEntity, new TimeSpan(0, 0, args.Effect.TimerReset));
    }
}
#endregion
