using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared.Traits.Events;

[Serializable, NetSerializable]
public sealed partial class LewdEggLayingDoAfterEvent : SimpleDoAfterEvent { }

[Serializable, NetSerializable]
public sealed partial class LewdEggLayingInsideDoAfterEvent : SimpleDoAfterEvent { }


