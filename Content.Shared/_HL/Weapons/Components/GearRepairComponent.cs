using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._HL.Weapons.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState] // Frontier: removed Access(typeof(ContrabandSystem))
public sealed partial class GearRepairComponent : Component
{
    [DataField("healAmount"), AutoNetworkedField]
    public int HealAmount = 10;

    /// <summary>
    ///     Sound played on repair begin
    /// </summary>
    [DataField("repairBeginSound"), AutoNetworkedField]
    public SoundSpecifier? RepairBeginSound = null;

    /// <summary>
    ///     Sound played on repair end
    /// </summary>
    [DataField("repairEndSound"), AutoNetworkedField]
    public SoundSpecifier? RepairEndSound = null;

    /// <summary>
    /// How long it takes to apply the damage.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    [DataField("delay")]
    public float Delay = 2f;
}
