using Content.Shared.EntityEffects.Effects.StatusEffects;
using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects;
using Content.Shared.Traits.Assorted;

namespace Content.Server.EntityEffects.Effects;

public sealed partial class PainkillersSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ExecuteEntityEffectEvent<Painkillers>>(OnExecute);
    }

    private void OnExecute(ref ExecuteEntityEffectEvent<Painkillers> args)
    {
        switch (args.Effect.Type)
        {
            case StatusEffectMetabolismType.Set:
            case StatusEffectMetabolismType.Add:
            {
                if (!TryComp<PainNumbnessComponent>(args.Args.TargetEntity, out var numbness))
                {
                    numbness = AddComp<PainNumbnessComponent>(args.Args.TargetEntity);
                    numbness.Permanent = false;
                    Dirty(args.Args.TargetEntity, numbness);
                }

                break;
            }

            case StatusEffectMetabolismType.Remove:
            {
                if (TryComp<PainNumbnessComponent>(args.Args.TargetEntity, out var numbness))
                {
                    if (!numbness.Permanent)
                        RemComp<PainNumbnessComponent>(args.Args.TargetEntity);
                }

                break;
            }
        }
    }
}
