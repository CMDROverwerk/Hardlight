using Content.Server.Abilities.Psionics;
using Content.Shared.EntityEffects;
using Content.Shared._HL.EntityEffects.Effects; // HardLight

#region HardLight-edit start
namespace Content.Server.Chemistry.ReagentEffects
{
    /// <summary>
    /// Removes psionics once.
    /// </summary>
    public sealed partial class ChemRemovePsionicSystem : EntitySystem
    {
        public override void Initialize()
        {
            base.Initialize();

            SubscribeLocalEvent<ExecuteEntityEffectEvent<ChemRemovePsionic>>(OnExecute);
        }

        private void OnExecute(ref ExecuteEntityEffectEvent<ChemRemovePsionic> args)
        {
            if (args.Args is EntityEffectReagentArgs reagentArgs && reagentArgs.Scale.Float() != 1f)
                return;

            EntityManager.System<PsionicAbilitiesSystem>().RemoveAllPsionicPowers(args.Args.TargetEntity);
        }
    }
}
#endregion
