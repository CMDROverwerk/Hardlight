using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects;
using Content.Shared.Animals.Components; // Moved the LewdEggLayingComponent to Shared
using Content.Server.Animals.Systems;

namespace Content.Server.EntityEffects.Effects
{
    /// <summary>
    /// Attempts to find a prizeball laying component and triggers its effects
    /// </summary>
    public sealed partial class RedeemSystem : EntitySystem
    {
        public override void Initialize()
        {
            base.Initialize();

            SubscribeLocalEvent<ExecuteEntityEffectEvent<Redeem>>(OnExecute);
        }

        private void OnExecute(ref ExecuteEntityEffectEvent<Redeem> args)
        {
            if (TryComp(args.Args.TargetEntity, out PrizeballLayingComponent? egglaying))
            {
                var amt = args.Args is EntityEffectReagentArgs reagentArgs ? (float) reagentArgs.Quantity : 1.0f;
                EntityManager.System<PrizeballLayingSystem>().Redeem(args.Args.TargetEntity, amt, egglaying);
            }
        }
    }
}
