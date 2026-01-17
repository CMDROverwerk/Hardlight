using Content.Shared.Actions;
using Content.Shared.Actions.Events;
using Content.Shared.DoAfter;
using Content.Shared.Animals.Components;
using Content.Shared.Popups;
using Content.Shared.Verbs;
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
using Content.Shared.IdentityManagement;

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

        SubscribeLocalEvent<LewdEggLayingComponent, GetVerbsEvent<InnateVerb>>(AddLayEggInsideVerb);
        SubscribeLocalEvent<LewdEggLayingComponent, ComponentShutdown>(OnCompRemove);
        SubscribeLocalEvent<LewdEggLayingComponent, LewdEggLayingActionEvent>(OnEggLayingAction);
        SubscribeLocalEvent<LewdEggLayingComponent, LewdEggLayingDoAfterEvent>(OnEggLayingDoAfter);
        SubscribeLocalEvent<LewdEggLayingComponent, LewdEggLayingInsideDoAfterEvent>(OnEggLayingInsideDoAfter);
        SubscribeLocalEvent<LewdEggLayingComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovespeed);
    }

    private void AddLayEggInsideVerb(Entity<LewdEggLayingComponent> user, ref GetVerbsEvent<InnateVerb> args)
    {
        // Todo figure out how to only make verb appear for player mobs
        var target = args.Target;
        if (!args.CanInteract || user.Owner == target || !user.Comp.hasEggs())// || !TryComp(target, out ActorComponent? actor))
            return;

        InnateVerb verbLayEgg = new()
        {
            Act = () => AttemptLayInside(user, target),
            Text = Loc.GetString($"lay-egg-inside-verb-get-text"),
            Priority = 1
        };
        args.Verbs.Add(verbLayEgg);
    }

    private void AttemptLayInside(Entity<LewdEggLayingComponent> user, EntityUid target)
    {
        var doargs = new DoAfterArgs(EntityManager, user.Owner, user.Comp.EggLayDelay, new LewdEggLayingInsideDoAfterEvent(), user.Owner, target)
        {
            BreakOnMove = true,
            BlockDuplicate = true,
            BreakOnDamage = true,
            CancelDuplicate = true,
        };

        _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-inside-start", ("entity", Identity.Entity(user.Owner, EntityManager)), ("target", Identity.Entity(target, EntityManager))), user);
        _doAfter.TryStartDoAfter(doargs);
    }

    private void OnCompRemove(EntityUid user, LewdEggLayingComponent comp, ComponentShutdown args)
    {
        _actions.RemoveAction(user, comp.ActionEntity);
    }

    private void OnRefreshMovespeed(EntityUid user, LewdEggLayingComponent eggLaying, RefreshMovementSpeedModifiersEvent args)
    {
        if (eggLaying.isHeavyOfEggs())
        {
            args.ModifySpeed(eggLaying.EggSlowMult, eggLaying.EggSlowMult);
        }
    }

    private void OnEggLayingAction(EntityUid user, LewdEggLayingComponent eggLaying, LewdEggLayingActionEvent args)
    {
        if (!eggLaying.hasEggs())
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-no-eggs"), user, user);
            return;
        }

        var doAfter = new DoAfterArgs(EntityManager, user, eggLaying.EggLayDelay, new LewdEggLayingDoAfterEvent(), user)
        {
            BreakOnMove = true,
            BlockDuplicate = true,
            BreakOnDamage = true,
            CancelDuplicate = true,
        };

        _popup.PopupClient(Loc.GetString("action-popup-lay-egg-user-start"), user, user);
        _doAfter.TryStartDoAfter(doAfter);
    }

    public void Inseminate(EntityUid user, float amount, LewdEggLayingComponent? eggLaying = null)
    {
        if (!Resolve(user, ref eggLaying) || eggLaying.Temporary)
            return;

        amount *= eggLaying.ProductionMult;

        bool hasEggsBefore = eggLaying.hasEggs();
        bool isHeavyBefore = eggLaying.isHeavyOfEggs();
        bool isFullBefore = eggLaying.isFullOfEggs();

        eggLaying.addEggs(amount);

        if(eggLaying.hasEggs() && !hasEggsBefore)
        {
            _actions.AddAction(user, ref eggLaying.ActionEntity, eggLaying.Action);
            _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-firstegg"), user, user);
        }
        else if(eggLaying.isHeavyOfEggs() && !isHeavyBefore)
        {
            _movementSpeedModifier.RefreshMovementSpeedModifiers(user);
            _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-heavyeggs"), user, user);
        }
        else if(eggLaying.isFullOfEggs() && !isFullBefore)
        {
            _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-fulleggs"), user, user);
        }
        else if(eggLaying.doFlavor())
        {
            _popup.PopupEntity(Loc.GetString(_random.Pick(eggLaying.FlavorMessages)), user, user);
        }

        DirtyField(user, eggLaying, nameof(LewdEggLayingComponent.eggs));
        DirtyField(user, eggLaying, nameof(LewdEggLayingComponent.eggsFlavorAccum));
    }

    private void OnEggLayingInsideDoAfter(EntityUid user, LewdEggLayingComponent myEggs, LewdEggLayingInsideDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target == null || !_timing.IsFirstTimePredicted)
            return;
            
        args.Handled = true;

        if (myEggs.Deleted || !myEggs.hasEggs())
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-noeggs"), user, user);
            return;
        }
        var target = args.Target.Value;

        _audio.PlayPvs(myEggs.EggLaySound, user);

        if (!TryComp<LewdEggLayingComponent>(target, out var theirEggs))
        {
            theirEggs = (LewdEggLayingComponent)Factory.GetComponent(Factory.GetComponentName<LewdEggLayingComponent>());
            EntityManager.AddComponent(target, theirEggs);
            theirEggs.Temporary = true;
            DirtyField(target, theirEggs, nameof(LewdEggLayingComponent.Temporary));
        }

        myEggs.addEggs(-1.0f);
        Inseminate(target, 1.0f/myEggs.ProductionMult, theirEggs);

        bool remove = false;
        if(myEggs.hasEggs())
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-inside-give-more", ("entity", Identity.Entity(target, EntityManager))), user, user);
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-inside-receive-more", ("entity", Identity.Entity(user, EntityManager))), target, target);
            args.Repeat = true;
        }
        else
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-inside-give-done", ("entity", Identity.Entity(target, EntityManager))), user, user);
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-inside-receive-done", ("entity", Identity.Entity(user, EntityManager))), target, target);
            _actions.RemoveAction(user, myEggs.ActionEntity);

            if(myEggs.Temporary)
                remove = true;
        }

        _movementSpeedModifier.RefreshMovementSpeedModifiers(user);

        if(remove)
        {
            EntityManager.RemoveComponent<LewdEggLayingComponent>(user);
        }
        else
        {
            DirtyField(user, myEggs, nameof(LewdEggLayingComponent.eggs));
        }
    }

    private void OnEggLayingDoAfter(EntityUid user, LewdEggLayingComponent eggLaying, LewdEggLayingDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;
            
        args.Handled = true;

        if (eggLaying.Deleted || !eggLaying.hasEggs())
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-noeggs"), user, user);
            return;
        }

        foreach (var ent in EntitySpawnCollection.GetSpawns(eggLaying.EggSpawn, _random))
        {
            Spawn(ent, Transform(user).Coordinates);
        }

        _audio.PlayPvs(eggLaying.EggLaySound, user);

        eggLaying.addEggs(-1.0f);

        bool remove = false;
        if(eggLaying.hasEggs())
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-user-more"), user, user);
            args.Repeat = true;
        }
        else
        {
            _popup.PopupClient(Loc.GetString("action-popup-lay-egg-user-done"), user, user);
            _actions.RemoveAction(user, eggLaying.ActionEntity);

            if(eggLaying.Temporary)
                remove = true;
        }
        _popup.PopupEntity(Loc.GetString("action-popup-lay-egg-others", ("entity", user)), user, Filter.PvsExcept(user), true);
        _movementSpeedModifier.RefreshMovementSpeedModifiers(user);

        if(remove)
        {
            EntityManager.RemoveComponent<LewdEggLayingComponent>(user);
        }
        else
        {
            DirtyField(user, eggLaying, nameof(LewdEggLayingComponent.eggs));
        }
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

/// <summary>
/// Is relayed at the end of the egglaying doafter.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class LewdEggLayingInsideDoAfterEvent : SimpleDoAfterEvent { }

