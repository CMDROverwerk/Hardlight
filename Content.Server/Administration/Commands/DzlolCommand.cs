using System.Linq;
using Content.Server.Zombies;
using Content.Shared.Administration;
using Content.Shared.Zombies;
using Robust.Server.Player;
using Robust.Shared.Console;

namespace Content.Server.Administration.Commands;

/// <summary>
///     Admin command to remove the zombie state from a target player.
///     Restores visual appearance (skin, eye color, base layers) and strips all zombie components.
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed class DzlolCommand : LocalizedCommands
{
    [Dependency] private readonly IEntityManager _entities = default!;
    [Dependency] private readonly ISharedPlayerManager _playerManager = default!;

    public override string Command => "dzlol";
    public override string Description => "Removes zombie state from the target player, restoring their appearance.";
    public override string Help => "dzlol <username>";

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
        {
            var names = _playerManager.Sessions.OrderBy(c => c.Name).Select(c => c.Name).ToArray();
            return CompletionResult.FromHintOptions(names, LocalizationManager.GetString("shell-argument-username-hint"));
        }

        return CompletionResult.Empty;
    }

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(LocalizationManager.GetString("shell-wrong-arguments-number"));
            return;
        }

        if (!_playerManager.TryGetSessionByUsername(args[0], out var session))
        {
            shell.WriteError(LocalizationManager.GetString("shell-target-player-does-not-exist"));
            return;
        }

        var target = session.AttachedEntity;
        if (target == null)
        {
            shell.WriteError("Target player has no attached entity.");
            return;
        }

        var zombieSystem = _entities.System<ZombieSystem>();

        // Restore visuals if they are a full zombie.
        if (_entities.TryGetComponent<ZombieComponent>(target.Value, out var zombieComp))
        {
            zombieSystem.UnZombify(target.Value, target.Value, zombieComp);
            _entities.RemoveComponent<ZombieComponent>(target.Value);
        }

        // Strip any pending infection and related components.
        _entities.RemoveComponent<PendingZombieComponent>(target.Value);
        _entities.RemoveComponent<ZombifyOnDeathComponent>(target.Value);
        _entities.RemoveComponent<IncurableZombieComponent>(target.Value);

        shell.WriteLine($"Removed zombie state from {args[0]}.");
    }
}
