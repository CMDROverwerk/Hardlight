using Robust.Shared.Audio;

namespace Content.Shared._HL.Weapons.Components;

[RegisterComponent] // Frontier: removed Access(typeof(ContrabandSystem))
public sealed partial class GearRepairComponent : Component
{
    [DataField("healAmount")]
    public int HealAmount = 10;

    /// <summary>
    ///     Sound played on repair begin
    /// </summary>
    [DataField("healingBeginSound")]
    public SoundSpecifier? RepairBeginSound = null;

    /// <summary>
    ///     Sound played on repair end
    /// </summary>
    [DataField("healingEndSound")]
    public SoundSpecifier? RepairEndSound = null;

    /// <summary>
    /// How long it takes to apply the damage.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("delay")]
    public float Delay = 2f;

}
