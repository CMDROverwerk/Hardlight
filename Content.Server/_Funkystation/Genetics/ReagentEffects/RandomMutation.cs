using Content.Server._Funkystation.Genetics.Components;
using Content.Server._Funkystation.Genetics.Systems;
using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects; // HardLight
using Robust.Shared.Random;

namespace Content.Server._Funkystation.Genetics.ReagentEffects;

#region HardLight-edit start
public sealed partial class RandomMutationSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ExecuteEntityEffectEvent<RandomMutation>>(OnExecute);
    }

    private void OnExecute(ref ExecuteEntityEffectEvent<RandomMutation> args)
    {
        if (args.Args.TargetEntity is not { Valid: true } entity)
            return;

        if (!HasComp<GeneticsComponent>(entity))
            return;

        if (!TryComp(entity, out GeneticsComponent? genetics) || genetics == null)
            return;

        var geneticsSystem = EntityManager.System<GeneticsSystem>();

        var scale = args.Args is EntityEffectReagentArgs reagentArgs ? reagentArgs.Scale.Float() : 1f;
        var attempts = _random.Next(args.Effect.MinMutations, args.Effect.MaxMutations + 1);

        for (var i = 0; i < attempts; i++)
        {
            if (_random.Prob(args.Effect.Chance * scale))
                geneticsSystem.TriggerRandomMutation(entity, genetics);
        }
    }
}
#endregion
