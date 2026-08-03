using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects;
using Content.Shared.Animals.Components; // Moved the LewdEggLayingComponent to Shared
using Content.Server.Animals.Systems;

namespace Content.Server.EntityEffects.Effects
{
    /// <summary>
    /// Attempts to find an egglaying or pregnancy component and triggers their effects
    /// </summary>
    public sealed partial class InseminateSystem : EntitySystem
    {
        public override void Initialize()
        {
            base.Initialize();

            SubscribeLocalEvent<ExecuteEntityEffectEvent<Inseminate>>(OnExecute);
        }

        private void OnExecute(ref ExecuteEntityEffectEvent<Inseminate> args)
        {
            if (TryComp(args.Args.TargetEntity, out LewdEggLayingComponent? egglaying))
            {
                var amt = args.Args is EntityEffectReagentArgs reagentArgs ? (float) reagentArgs.Quantity : 1.0f;
                EntityManager.System<LewdEggLayingSystem>().Inseminate(args.Args.TargetEntity, amt, egglaying);
            }
        }
    }
}
