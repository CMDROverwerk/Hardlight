using Content.Shared.Animals.Systems;
using Content.Shared.Storage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Generic;

namespace Content.Shared.Animals.Components;

/// <summary>
///     This component handles egg laying for the Egg layer trait
/// </summary>

[RegisterComponent, NetworkedComponent, Access(typeof(LewdEggLayingSystem)), AutoGenerateComponentState(fieldDeltas: true)]
public sealed partial class LewdEggLayingComponent : Component
{
    /// <summary>
    /// The entity needed to actually preform sericulture. This will be granted (and removed) depending on if eggs are layable
    /// </summary>
    [DataField]
    public EntProtoId Action = "ActionLewdLayEgg";

    [DataField]
    [AutoNetworkedField]
    public EntityUid? ActionEntity;

    /// <summary>
    ///     Messages while producing eggs
    /// </summary>
    [DataField]
    public IReadOnlyList<string> FlavorMessages = new[]
    {
        "action-popup-lay-egg-flavor-1",
        "action-popup-lay-egg-flavor-2",
        "action-popup-lay-egg-flavor-3",
        "action-popup-lay-egg-flavor-4"
    };

    /// <summary>
    ///     The item that gets laid/spawned, retrieved from animal prototype.
    /// </summary>
    [DataField(required: true)]
    public List<EntitySpawnEntry> EggSpawn = new();

    /// <summary>
    ///     The sound played when egg pops out
    /// </summary>
    [DataField]
    public SoundSpecifier EggLaySound = new SoundPathSpecifier("/Audio/Effects/pop.ogg");

    /// <summary>
    ///     How many eggs produced per unit of cum
    /// </summary>
    [DataField]
    public float ProductionMult = 0.1f;

    /// <summary>
    ///     How many eggs between each flavor text
    /// </summary>
    [DataField]
    public float FlavorFreq = 6.0f;

    /// <summary>
    ///     The number of eggs when movespeed is slowed
    /// </summary>
    [DataField]
    public float EggSlowThreshold = 10;

    /// <summary>
    ///     The max number of eggs you can hold
    /// </summary>
    [DataField]
    public float MaxEggs = 24;

    /// <summary>
    ///     How much the user is slowed by eggs
    /// </summary>
    [DataField]
    public float EggSlowMult = 0.8f;

    /// <summary>
    ///     How long it takes for the egg to come out
    /// </summary>
    [DataField]
    public float EggLayDelay = 5.0f;

    /// <summary>
    /// The number of eggs in your belly
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [AutoNetworkedField]
    public float eggs = 0;

    /// <summary>
    /// The number of eggs produced since last flavor text
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [AutoNetworkedField]
    public float eggsFlavorAccum = 0;

    /// <summary>
    /// The number of eggs produced since last flavor text
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [AutoNetworkedField]
    public bool Temporary = false;

    public void addEggs(float amt)
    {
        eggs = Math.Clamp(eggs + amt, 0, MaxEggs);
    }
    public bool hasEggs()
    {
        return eggs >= 1.0f;
    }
    public bool isHeavyOfEggs()
    {
        return eggs >= EggSlowThreshold;
    }
    public bool isFullOfEggs()
    {
        return eggs >= MaxEggs;
    }
    public bool doFlavor(float amt)
    {
        eggsFlavorAccum += Math.Abs(amt);
        if(eggsFlavorAccum >= FlavorFreq)
        {
            eggsFlavorAccum -= FlavorFreq;
            return true;
        }
        return false;
    }
}
