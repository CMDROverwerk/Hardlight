using Content.Server.Psionics;
using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects;

#region HardLight-edit start
namespace Content.Server.Chemistry.ReagentEffects
{
    /// <summary>
    /// Rerolls psionics once.
    /// </summary>
    public sealed partial class ChemRerollPsionicSystem : EntitySystem
    {
        public override void Initialize()
        {
            base.Initialize();

            SubscribeLocalEvent<ExecuteEntityEffectEvent<ChemRerollPsionic>>(OnExecute);
        }

        private void OnExecute(ref ExecuteEntityEffectEvent<ChemRerollPsionic> args)
        {
            EntityManager.System<PsionicsSystem>()
                .RerollPsionics(args.Args.TargetEntity, bonusMuliplier: args.Effect.BonusMultiplier);
        }
    }
}
#endregion
