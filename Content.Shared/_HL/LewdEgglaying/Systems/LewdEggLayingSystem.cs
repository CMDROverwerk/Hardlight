using Content.Shared.Actions;
using Content.Shared.Actions.Events;
using Content.Shared.DoAfter;
using Content.Shared.Animals.Components;
using Content.Shared.Popups;
using Content.Shared.Storage;
using Content.Shared.Movement.Systems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;

namespace Content.Shared.Animals.Systems;

/// <summary>
///     Gives the ability to lay eggs/other things;
///     produces endlessly if the owner does not have a HungerComponent.
/// </summary>
public sealed class LewdEggLayingSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _movementSpeedModifier = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<LewdEggLayingComponent, ComponentShutdown>(OnCompRemove);
        SubscribeLocalEvent<LewdEggLayingComponent, LewdEggLayingActionEvent>(OnEggLayingAction);
        SubscribeLocalEvent<LewdEggLayingComponent, LewdEggLayingDoAfterEvent>(OnEggLayingDoAfter);
        SubscribeLocalEvent<LewdEggLayingComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovespeed);
    }

    private void OnCompRemove(EntityUid uid, LewdEggLayingComponent comp, ComponentShutdown args)
    {
        _actions.RemoveAction(uid, comp.ActionEntity);
    }

    private void OnRefreshMovespeed(EntityUid uid, LewdEggLayingComponent eggLaying, RefreshMovementSpeedModifiersEvent args)
    {
        if (eggLaying.isHeavyOfEggs())
        {
            args.ModifySpeed(eggLaying.EggSlowMult, eggLaying.EggSlowMult);
        }
    }

    private void OnEggLayingAction(EntityUid uid, LewdEggLayingComponent eggLaying, LewdEggLayingActionEvent args)
    {
        if (!eggLaying.hasEggs())
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-no-eggs"), uid, uid);
            return;
        }

        var doAfter = new DoAfterArgs(EntityManager, uid, eggLaying.EggLayDelay, new LewdEggLayingDoAfterEvent(), uid)
        {
            BreakOnMove = true,
            BlockDuplicate = true,
            BreakOnDamage = true,
            CancelDuplicate = true,
        };

        _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-user-start"), uid, uid);
        _doAfter.TryStartDoAfter(doAfter);
    }

    public void Inseminate(EntityUid uid, float amount, LewdEggLayingComponent? eggLaying = null)
    {
        if (!Resolve(uid, ref eggLaying))
            return;

        amount *= eggLaying.ProductionMult;

        bool hasEggsBefore = eggLaying.hasEggs();
        bool isHeavyBefore = eggLaying.isHeavyOfEggs();
        bool isFullBefore = eggLaying.isFullOfEggs();

        eggLaying.addEggs(amount);

        if(eggLaying.hasEggs() && !hasEggsBefore)
        {
            _actions.AddAction(uid, ref eggLaying.ActionEntity, eggLaying.Action);
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-firstegg"), uid, uid);
        }
        else if(eggLaying.isHeavyOfEggs() && !isHeavyBefore)
        {
            _movementSpeedModifier.RefreshMovementSpeedModifiers(uid);
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-heavyeggs"), uid, uid);
        }
        else if(eggLaying.isFullOfEggs() && !isFullBefore)
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-fulleggs"), uid, uid);
        }
        else if(eggLaying.doFlavor(amount))
        {
            _popup.PopupClient(Loc.GetString(_random.Pick(eggLaying.FlavorMessages)), uid, uid);
        }

        DirtyField(uid, eggLaying, nameof(LewdEggLayingComponent.eggs));
        DirtyField(uid, eggLaying, nameof(LewdEggLayingComponent.eggsFlavorAccum));
    }

    private void OnEggLayingDoAfter(EntityUid uid, LewdEggLayingComponent eggLaying, LewdEggLayingDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        if (eggLaying.Deleted || !eggLaying.hasEggs())
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-noeggs"), uid, uid);
            return;
        }

        foreach (var ent in EntitySpawnCollection.GetSpawns(eggLaying.EggSpawn, _random))
        {
            Spawn(ent, Transform(uid).Coordinates);
        }
        _audio.PlayPvs(eggLaying.EggLaySound, uid);

        eggLaying.addEggs(-1.0f);
        _movementSpeedModifier.RefreshMovementSpeedModifiers(uid);

        if(eggLaying.hasEggs())
        {
            _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-user-more"), uid, uid);
            args.Repeat = true;
        }
        else
        {
            _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-user-done"), uid, uid);
            _actions.RemoveAction(uid, eggLaying.ActionEntity);
        }
        _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-others", ("entity", uid)), uid, Filter.PvsExcept(uid), true);

        DirtyField(uid, eggLaying, nameof(LewdEggLayingComponent.eggs));
    }
}


/// <summary>
/// Should be relayed upon using the action.
/// </summary>
public sealed partial class LewdEggLayingActionEvent : InstantActionEvent { }

/// <summary>
/// Is relayed at the end of the egglaying doafter.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class LewdEggLayingDoAfterEvent : SimpleDoAfterEvent { }

