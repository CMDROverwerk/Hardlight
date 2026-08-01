using Robust.Shared.GameStates;

namespace Content.Shared._HL.Weapons.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState] // Frontier: removed Access(typeof(ContrabandSystem))
public sealed partial class GearDegradationComponent : Component
{
    [DataField("degradeChance")]
    public float DegradeChance = 1f;

    [DataField("maxHealth")]
    public int MaxHealth = 100;


    /// <summary>
    /// Multiplier to the chance of a gear malfunction based on damage percentage
    /// At 1.0f gear at 50% degradation has a 50% chance to malfunction
    /// </summary>
    [DataField("malfunctionChanceMultiplier")]
    public float MalfunctionChanceMultiplier = 0.1f;

    [DataField("malfunctionThreshold")]
    public float MalfunctionThreshold = 0.5f;

    [AutoNetworkedField]
    public int CurrentHealth = 100;

}

public enum GearType
{
    MeleeWeapon,
    RangedWeapon,
    Armor
}
