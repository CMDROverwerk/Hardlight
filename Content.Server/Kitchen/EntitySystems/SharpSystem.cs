using Content.Server.Body.Systems;
using Content.Server.Kitchen.Components;
using Content.Server.Nutrition.EntitySystems;
using Content.Shared.Body.Components;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.Interaction;
using Content.Shared.Nutrition.Components;
using Content.Shared.Popups;
using Content.Shared.Storage;
using Content.Shared.Verbs;
using Content.Shared.Destructible;
using Content.Shared.DoAfter;
using Content.Shared.Hands.Components;
using Content.Shared.Kitchen;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Server.Containers;
using Robust.Server.GameObjects;
using Robust.Shared.Random;
using Robust.Shared.Utility;
using System.Collections.Generic;
using Content.Server.Stack;
using Content.Shared.Stacks;

namespace Content.Server.Kitchen.EntitySystems;

public sealed class SharpSystem : EntitySystem
{
    [Dependency] private readonly BodySystem _bodySystem = default!;
    [Dependency] private readonly SharedDestructibleSystem _destructibleSystem = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfterSystem = default!;
    [Dependency] private readonly SharedPopupSystem _popupSystem = default!;
    [Dependency] private readonly ContainerSystem _containerSystem = default!;
    [Dependency] private readonly MobStateSystem _mobStateSystem = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly IRobustRandom _robustRandom = default!;
    [Dependency] private readonly StackSystem _stackSystem = default!;
    [Dependency] private readonly ISharedAdminLogManager _adminLogger = default!;
    // Track original stack counts for targets when a butcher DoAfter is started.
    private readonly Dictionary<EntityUid, int> _originalStackCounts = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SharpComponent, AfterInteractEvent>(OnAfterInteract, before: [typeof(UtensilSystem)]);
        SubscribeLocalEvent<SharpComponent, SharpDoAfterEvent>(OnDoAfter);

        SubscribeLocalEvent<ButcherableComponent, GetVerbsEvent<InteractionVerb>>(OnGetInteractionVerbs);
    }

    private void OnAfterInteract(EntityUid uid, SharpComponent component, AfterInteractEvent args)
    {
        if (args.Handled || args.Target is null || !args.CanReach)
            return;

        if (TryStartButcherDoafter(uid, args.Target.Value, args.User))
            args.Handled = true;
    }

    private bool TryStartButcherDoafter(EntityUid knife, EntityUid target, EntityUid user)
    {
        if (!TryComp<ButcherableComponent>(target, out var butcher))
            return false;

        if (!TryComp<SharpComponent>(knife, out var sharp))
            return false;

        if (TryComp<MobStateComponent>(target, out var mobState) && !_mobStateSystem.IsDead(target, mobState))
            return false;

        if (butcher.Type != ButcheringType.Knife && target != user)
        {
            _popupSystem.PopupEntity(Loc.GetString("butcherable-different-tool", ("target", target)), knife, user);
            return false;
        }

        if (!sharp.Butchering.Add(target))
            return false;

        // if the user isn't the entity with the sharp component,
        // they will need to be holding something with their hands, so we set needHand to true
        // so that the doafter can be interrupted if they drop the item in their hands
        var needHand = user != knife;

        // Record the original stack count (if any) so we can butcher the correct number
        // even if the stack gets modified during the DoAfter.
        if (TryComp<StackComponent>(target, out var startStack) && startStack.Count > 1)
        {
            _originalStackCounts[target] = startStack.Count;
        }

        var doAfter =
            new DoAfterArgs(EntityManager, user, sharp.ButcherDelayModifier * butcher.ButcherDelay, new SharpDoAfterEvent(), knife, target: target, used: knife)
            {
                BreakOnDamage = true,
                BreakOnMove = true,
                NeedHand = needHand,
            };
        _doAfterSystem.TryStartDoAfter(doAfter);
        return true;
    }

    private void OnDoAfter(EntityUid uid, SharpComponent component, DoAfterEvent args)
    {
        if (args.Handled || !TryComp<ButcherableComponent>(args.Args.Target, out var butcher))
            return;

        if (args.Cancelled)
        {
            component.Butchering.Remove(args.Args.Target.Value);
            if (args.Args.Target.HasValue)
                _originalStackCounts.Remove(args.Args.Target.Value);
            return;
        }

        component.Butchering.Remove(args.Args.Target.Value);
        if (args.Args.Target.HasValue)
            _originalStackCounts.Remove(args.Args.Target.Value);

        if (_containerSystem.IsEntityInContainer(args.Args.Target.Value))
        {
            args.Handled = true;
            return;
        }

        EntityUid popupEnt = default!;

        // If this is a stacked target, split and process each item individually so
        // butchering scales with the stack size.
        if (TryComp<StackComponent>(args.Args.Target.Value, out var stack) && stack.Count > 1)
        {
            // Process items one-by-one. We recompute the spawn list per item for proper randomness.
            // Prefer the originally recorded stack count so we butcher the intended number
            // even if the stack was modified during the DoAfter. Fall back to the current
            // stack count if we don't have a recorded value.
            var toProcess = _originalStackCounts.TryGetValue(args.Args.Target.Value, out var orig) ? orig : stack.Count;
            for (var i = 0; i < toProcess; i++)
            {
                EntityUid processTarget;

                // If more than one remains, split off a single-item entity to process.
                if (TryComp<StackComponent>(args.Args.Target.Value, out stack) && stack.Count > 1)
                {
                    var spawnPos = Transform(args.Args.Target.Value).Coordinates;
                    var split = _stackSystem.Split(args.Args.Target.Value, 1, spawnPos, stack);
                    if (split == null)
                        continue;
                    processTarget = split.Value;
                }
                else
                {
                    processTarget = args.Args.Target.Value;
                }

                var spawnEntitiesLocal = EntitySpawnCollection.GetSpawns(butcher.SpawnedEntities, _robustRandom);
                var coordsLocal = _transform.GetMapCoordinates(processTarget);
                foreach (var proto in spawnEntitiesLocal)
                {
                    popupEnt = Spawn(proto, coordsLocal.Offset(_robustRandom.NextVector2(0.25f)));
                }

                var hasBodyLocal = TryComp<BodyComponent>(processTarget, out var bodyLocal);
                var popupTypeLocal = hasBodyLocal ? PopupType.LargeCaution : PopupType.Small;

                _popupSystem.PopupEntity(Loc.GetString("butcherable-knife-butchered-success", ("target", processTarget), ("knife", uid)),
                    popupEnt, args.Args.User, popupTypeLocal);

                if (hasBodyLocal)
                    _bodySystem.GibBody(processTarget, body: bodyLocal);

                _destructibleSystem.DestroyEntity(processTarget);

                _adminLogger.Add(LogType.Gib,
                    $"{EntityManager.ToPrettyString(args.User):user} " +
                    $"has butchered {EntityManager.ToPrettyString(processTarget):target} " +
                    $"with {EntityManager.ToPrettyString(args.Used):knife}");
            }

            args.Handled = true;
            // Clean up stored original count if still present.
            _originalStackCounts.Remove(args.Args.Target.Value);
            return;
        }

        // Non-stacked behavior (unchanged)
        var spawnEntities = EntitySpawnCollection.GetSpawns(butcher.SpawnedEntities, _robustRandom);
        var coords = _transform.GetMapCoordinates(args.Args.Target.Value);
        foreach (var proto in spawnEntities)
        {
            // distribute the spawned items randomly in a small radius around the origin
            popupEnt = Spawn(proto, coords.Offset(_robustRandom.NextVector2(0.25f)));
        }

        var hasBody = TryComp<BodyComponent>(args.Args.Target.Value, out var body);

        // only show a big popup when butchering living things.
        var popupType = PopupType.Small;
        if (hasBody)
            popupType = PopupType.LargeCaution;

        _popupSystem.PopupEntity(Loc.GetString("butcherable-knife-butchered-success", ("target", args.Args.Target.Value), ("knife", uid)),
            popupEnt, args.Args.User, popupType);

        if (hasBody)
            _bodySystem.GibBody(args.Args.Target.Value, body: body);

        _destructibleSystem.DestroyEntity(args.Args.Target.Value);

        args.Handled = true;

        _adminLogger.Add(LogType.Gib,
            $"{EntityManager.ToPrettyString(args.User):user} " +
            $"has butchered {EntityManager.ToPrettyString(args.Target):target} " +
            $"with {EntityManager.ToPrettyString(args.Used):knife}");
    }

    private void OnGetInteractionVerbs(EntityUid uid, ButcherableComponent component, GetVerbsEvent<InteractionVerb> args)
    {
        if (component.Type != ButcheringType.Knife || !args.CanAccess || !args.CanInteract)
            return;

        // if the user has no hands, don't show them the verb if they have no SharpComponent either
        if (!TryComp<SharpComponent>(args.User, out var userSharpComp) && args.Hands == null)
            return;

        var disabled = false;
        string? message = null;

        // if the user has hands
        // and the item they're holding doesn't have the SharpComponent
        // disable the verb
        if (!TryComp<SharpComponent>(args.Using, out var usingSharpComp) && args.Hands != null)
        {
            disabled = true;
            message = Loc.GetString("butcherable-need-knife",
                ("target", uid));
        }
        else if (_containerSystem.IsEntityInContainer(uid))
        {
            disabled = true;
            message = Loc.GetString("butcherable-not-in-container",
                ("target", uid));
        }
        else if (TryComp<MobStateComponent>(uid, out var state) && !_mobStateSystem.IsDead(uid, state))
        {
            disabled = true;
            message = Loc.GetString("butcherable-mob-isnt-dead");
        }

        // set the object doing the butchering to the item in the user's hands or to the user themselves
        // if either has the SharpComponent
        EntityUid sharpObject = default;
        if (usingSharpComp != null)
            sharpObject = args.Using!.Value;
        else if (userSharpComp != null)
            sharpObject = args.User;

        InteractionVerb verb = new()
        {
            Act = () =>
            {
                if (!disabled)
                    TryStartButcherDoafter(sharpObject, args.Target, args.User);
            },
            Message = message,
            Disabled = disabled,
            Icon = new SpriteSpecifier.Texture(new ("/Textures/Interface/VerbIcons/cutlery.svg.192dpi.png")),
            Text = Loc.GetString("butcherable-verb-name"),
        };

        args.Verbs.Add(verb);
    }
}
