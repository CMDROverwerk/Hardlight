using Content.Server.Botany.Components;
using Content.Server.Kitchen.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Server.Stack;
using Content.Shared.Stacks;
using Content.Shared.Interaction;
using Content.Shared.Random;
using Robust.Shared.Containers;

namespace Content.Server.Botany.Systems;

public sealed class LogSystem : EntitySystem
{
    [Dependency] private readonly SharedHandsSystem _handsSystem = default!;
    [Dependency] private readonly SharedContainerSystem _containerSystem = default!;
    [Dependency] private readonly StackSystem _stackSystem = default!;
    [Dependency] private readonly RandomHelperSystem _randomHelper = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<LogComponent, InteractUsingEvent>(OnInteractUsing);
    }

    private void OnInteractUsing(EntityUid uid, LogComponent component, InteractUsingEvent args)
    {
        if (!HasComp<SharpComponent>(args.Used))
            return;

        // if in some container, try pick up, else just drop to world
        var inContainer = _containerSystem.IsEntityInContainer(uid);
        var pos = Transform(uid).Coordinates;

        // If this is a stacked entity, split and process each item individually so
        // chopping scales with the stack size.
        if (TryComp<StackComponent>(uid, out var stack) && stack.Count > 1)
        {
            var toProcess = stack.Count;
            for (var i = 0; i < toProcess; i++)
            {
                EntityUid processTarget;

                if (TryComp<StackComponent>(uid, out stack) && stack.Count > 1)
                {
                    var split = _stackSystem.Split(uid, 1, pos, stack);
                    if (split == null)
                        continue;
                    processTarget = split.Value;
                }
                else
                {
                    processTarget = uid;
                }

                var procPos = Transform(processTarget).Coordinates;
                for (var j = 0; j < component.SpawnCount; j++)
                {
                    var plank = Spawn(component.SpawnedPrototype, procPos);

                    if (inContainer)
                        _handsSystem.PickupOrDrop(args.User, plank);
                    else
                    {
                        var xform = Transform(plank);
                        _containerSystem.AttachParentToContainerOrGrid((plank, xform));
                        xform.LocalRotation = 0;
                        _randomHelper.RandomOffset(plank, 0.25f);
                    }
                }

                QueueDel(processTarget);
            }

            args.Handled = true;
            return;
        }

        for (var i = 0; i < component.SpawnCount; i++)
        {
            var plank = Spawn(component.SpawnedPrototype, pos);

            if (inContainer)
                _handsSystem.PickupOrDrop(args.User, plank);
            else
            {
                var xform = Transform(plank);
                _containerSystem.AttachParentToContainerOrGrid((plank, xform));
                xform.LocalRotation = 0;
                _randomHelper.RandomOffset(plank, 0.25f);
            }
        }

        QueueDel(uid);
        args.Handled = true;
    }
}
