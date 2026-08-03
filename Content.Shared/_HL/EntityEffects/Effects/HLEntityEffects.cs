using Content.Shared.EntityEffects.Effects.StatusEffects;
using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Shared._HL.EntityEffects.Effects;

public sealed partial class ChemRemovePsionic : EventEntityEffect<ChemRemovePsionic>
{
    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-chem-remove-psionic", ("chance", Probability));
}

public sealed partial class ChemRerollPsionic : EventEntityEffect<ChemRerollPsionic>
{
    [DataField("bonusMultiplier")]
    public float BonusMultiplier = 1f;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-chem-reroll-psionic", ("chance", Probability));
}

public sealed partial class Inseminate : EventEntityEffect<Inseminate>
{
    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-inseminate", ("chance", Probability));
}

public sealed partial class MutationRemoval : EventEntityEffect<MutationRemoval>
{
    [DataField]
    public float Chance = 1.0f;

    [DataField]
    public int MinRemovals = 1;

    [DataField]
    public int MaxRemovals = 1;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-mutation-removal", ("chance", Probability));
}

public sealed partial class RandomMutation : EventEntityEffect<RandomMutation>
{
    /// <summary>
    /// Chance that a random mutation is triggered each time the effect runs.
    /// </summary>
    [DataField]
    public float Chance = 1.0f;

    /// <summary>
    /// Minimum number of mutations to attempt.
    /// </summary>
    [DataField]
    public int MinMutations = 1;

    /// <summary>
    /// Maximum number of mutations to attempt.
    /// </summary>
    [DataField]
    public int MaxMutations = 1;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-mutation", ("chance", Probability));
}

public sealed partial class Painkillers : EventEntityEffect<Painkillers>
{
    [DataField]
    public StatusEffectMetabolismType Type = StatusEffectMetabolismType.Add;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
    {
        switch (Type)
        {
            case StatusEffectMetabolismType.Set:
            case StatusEffectMetabolismType.Add:
                return Loc.GetString("reagent-effect-guidebook-painkillers");
            case StatusEffectMetabolismType.Remove:
                return Loc.GetString("reagent-effect-guidebook-painkillers-remove");
        }

        return "This should never happen!";
    }
}

public sealed partial class Redeem : EventEntityEffect<Redeem>
{
    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-redeem", ("chance", Probability));
}

public sealed partial class ResetParacusia : EventEntityEffect<ResetParacusia>
{
    [DataField("TimerReset")]
    public int TimerReset = 600;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-reset-paracusia", ("chance", Probability));
}

public sealed partial class RestoreBloodReagent : EventEntityEffect<RestoreBloodReagent>
{
    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-restore-blood-reagent");
}
