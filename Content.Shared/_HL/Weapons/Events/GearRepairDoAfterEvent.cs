using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._HL.Weapons.Events;

[Serializable, NetSerializable]
public sealed partial class GearRepairDoAfterEvent : SimpleDoAfterEvent
{

}
