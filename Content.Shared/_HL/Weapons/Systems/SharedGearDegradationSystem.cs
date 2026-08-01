using Content.Shared._HL.Weapons.Components;
using Content.Shared._HL.Weapons.Events;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Stacks;
using Content.Shared.Popups;
using Content.Shared.PowerCell.Components;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Random;

namespace Content.Shared._HL.Weapons.Systems;

public sealed class SharedGearDegradationSystem : EntitySystem
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedInteractionSystem _interactionSystem = default!;
    [Dependency] private readonly SharedPopupSystem _popupSystem = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedStackSystem _stacks = default!;
    [Dependency] private readonly ISharedAdminLogManager _adminLogger = default!;
    [Dependency] private readonly SharedGunSystem _gunSystem = default!;
    [Dependency] private readonly ItemSlotsSystem _itemSlotsSystem = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly INetManager _netManager = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GearDegradationComponent, GunShotEvent>(OnGunShot);
        SubscribeLocalEvent<GearDegradationComponent, MeleeHitEvent>(OnMeleeHit);
        SubscribeLocalEvent<GearDegradationComponent, ExaminedEvent>(OnDetailedExamine);
        SubscribeLocalEvent<GearDegradationComponent, GearRepairDoAfterEvent>(OnDoAfter);
        SubscribeLocalEvent<GearRepairComponent, AfterInteractEvent>(OnRepairAfterInteract);
    }

    private void OnRepairAfterInteract(EntityUid uid, GearRepairComponent component, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target == null)
            return;

        if (!HasComp<GearDegradationComponent>(args.Target.Value))
            return;

        args.Handled = true;
        TryRepair(uid, args.User, args.Target.Value, component);
    }

    public bool TryRepair(EntityUid uid, EntityUid user, EntityUid target, GearRepairComponent component)
    {
        if (!TryComp<GearDegradationComponent>(target, out var gearDegradationComponent))
            return false;

        if (user != target && !_interactionSystem.InRangeUnobstructed(user, target, popup: true))
            return false;

        if (TryComp<StackComponent>(uid, out var stack) && stack.Count < 1)
            return false;

        if (!IsDamaged(gearDegradationComponent))
        {
            _popupSystem.PopupClient(Loc.GetString("gear-repair-cant-use", ("item", uid)), uid, user);
            return false;
        }

        _audio.PlayPredicted(component.RepairBeginSound, uid, user);

        var doAfterEventArgs =
            new DoAfterArgs(EntityManager,
                user,
                component.Delay,
                new GearRepairDoAfterEvent(),
                target,
                target: target,
                used: uid)
            {
                NeedHand = true,
                BreakOnMove = true,
                BreakOnWeightlessMove = false,
                BreakOnDamage = true
            };

        _doAfter.TryStartDoAfter(doAfterEventArgs);
        return true;
    }

    private bool IsDamaged(GearDegradationComponent component)
    {
        return (component.CurrentHealth < component.MaxHealth);
    }

    private void ApplyRepair(EntityUid uid, GearDegradationComponent component, int repairAmount)
    {
        var newHealth = Math.Clamp(component.CurrentHealth + repairAmount, 0, component.MaxHealth);
        var healthRestored = newHealth - component.CurrentHealth;
        component.CurrentHealth = newHealth;
        Dirty(uid, component);
        _adminLogger.Add(LogType.Healed,
            $"{ToPrettyString(uid):user} repaired {ToPrettyString(uid):target} for {healthRestored} damage");
    }

    private void OnDoAfter(EntityUid uid, GearDegradationComponent component, ref GearRepairDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Used == null)
            return;

        if (!TryComp(args.Used, out GearRepairComponent? repairComponent))
            return;

        ApplyRepair(uid, component, repairComponent.HealAmount);

        _audio.PlayPredicted(repairComponent.RepairEndSound, uid, args.User);

        bool stackEmpty = false;
        if (TryComp<StackComponent>(args.Used.Value, out var stackComp))
        {
            _stacks.Use(args.Used.Value, 1, stackComp);

            if (_stacks.GetCount(args.Used.Value, stackComp) <= 0)
                stackEmpty = true;
        }
        else
        {
            QueueDel(args.Used.Value);
        }


        // Logic to determine the whether or not to repeat the repair action
        args.Handled = true;
        if (IsDamaged(component) && !stackEmpty)
        {
            args.Repeat = true;
        }
        else
        {
            args.Repeat = false;
            _popupSystem.PopupClient(Loc.GetString("gear-repair-finished-using", ("item", args.Used)), uid, args.User);
        }
    }

    private void OnDetailedExamine(EntityUid uid, GearDegradationComponent component, ExaminedEvent args)
    {
        var stateMessage = "";

        if (component.CurrentHealth >= component.MaxHealth)
        {
            stateMessage = Loc.GetString("gear-degradation-state-pristine");
        }
        else if (component.CurrentHealth >= component.MaxHealth * 0.8f)
        {
            stateMessage = Loc.GetString("gear-degradation-state-good");
        }
        else if (component.CurrentHealth >= component.MaxHealth * 0.6f)
        {
            stateMessage = Loc.GetString("gear-degradation-state-used");
        }
        else if (component.CurrentHealth >= component.MaxHealth * 0.4f)
        {
            stateMessage = Loc.GetString("gear-degradation-state-worn");
        }
        else if (component.CurrentHealth >= component.MaxHealth * 0.2f)
        {
            stateMessage = Loc.GetString("gear-degradation-state-decrepit");
        }
        else
        {
            stateMessage = Loc.GetString("gear-degradation-state-bad");
        }

        using (args.PushGroup(nameof(GearDegradationComponent)))
        {
            args.PushMarkup(stateMessage);
        }
    }

    private void OnMeleeHit(Entity<GearDegradationComponent> component, ref MeleeHitEvent args)
    {
        if (_netManager.IsClient)
            return;

        Degrade(component);
    }

    private void OnGunShot(Entity<GearDegradationComponent> component, ref GunShotEvent args)
    {
        if (_netManager.IsClient)
            return;

        Degrade(component);
        ApplyGunMalfunction(component, ref args);
    }

    private void ApplyGunMalfunction(Entity<GearDegradationComponent> component, ref GunShotEvent args)
    {
        var comp = component.Comp;
        // Check if gun is damaged enough for a malfunction
        if (comp.CurrentHealth >= comp.MaxHealth * comp.MalfunctionThreshold)
            return;
        var healthPercentage =  (float) comp.CurrentHealth / comp.MaxHealth;
        var malfunctionChance = (1.0f - healthPercentage) * comp.MalfunctionChanceMultiplier;
        if (!_random.Prob(malfunctionChance))
            return;
        var eventArgs = args;
        //Apply a malfunction

        var possibleMalfunctions = new List<Action>();
        if (healthPercentage < 0.5f)
        {
            if(TryComp<ChamberMagazineAmmoProviderComponent>(component, out var chamberMagazineComponent))
                possibleMalfunctions.Add(() => _gunSystem.SetBoltClosed(component, chamberMagazineComponent, false, eventArgs.User));
        }

        if (healthPercentage < 0.1f)
        {
            if(TryComp<ChamberMagazineAmmoProviderComponent>(component, out var chamberMagazineComponent))
                possibleMalfunctions.Add(() => _gunSystem.EjectMagazine(component, chamberMagazineComponent));

            if (TryComp<PowerCellSlotComponent>(component, out var powerCellSlot))
                possibleMalfunctions.Add(() => _itemSlotsSystem.TryEject(component, powerCellSlot.CellSlotId, null, out _));
        }

        if (possibleMalfunctions.Count > 0)
            _random.Pick(possibleMalfunctions)();
    }

    private void Degrade(Entity<GearDegradationComponent> component)
    {
        if (_random.Prob(component.Comp.DegradeChance))
        {
            component.Comp.CurrentHealth--;
            Dirty(component);
        }
    }
}
