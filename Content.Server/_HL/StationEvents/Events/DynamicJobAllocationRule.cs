using System;
using System.Linq;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Rules;
using Content.Server.Roles.Jobs;
using Content.Server.Station.Components;
using Content.Server.Station.Systems;
using Content.Server.StationEvents.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Roles;
using JetBrains.Annotations;
using Robust.Server.Player;
using Robust.Shared.Timing;

namespace Content.Server.StationEvents.Events;

[UsedImplicitly]
public sealed class DynamicJobAllocationRule : GameRuleSystem<DynamicJobAllocationRuleComponent>
{
    [Dependency] private readonly StationJobsSystem _stationJobs = default!;
    [Dependency] private readonly IPlayerManager _playerManager = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly JobSystem _jobs = default!;

    public override void Initialize()
    {
        base.Initialize();
        
        SubscribeLocalEvent<DynamicJobAllocationRuleComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(EntityUid uid, DynamicJobAllocationRuleComponent component, ComponentStartup args)
    {
        Log.Info("DynamicJobAllocation: Component startup triggered!");
        AdjustJobSlots(uid, component);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<DynamicJobAllocationRuleComponent, GameRuleComponent>();
        while (query.MoveNext(out var uid, out var comp, out var gameRule))
        {
            if (!GameTicker.IsGameRuleActive(uid, gameRule))
                continue;

            comp.TimeSinceLastCheck += frameTime;

            if (comp.TimeSinceLastCheck >= comp.CheckInterval)
            {
                comp.TimeSinceLastCheck = 0f;
                AdjustJobSlots(uid, comp);
            }
        }
    }

    private void AdjustJobSlots(EntityUid uid, DynamicJobAllocationRuleComponent component)
    {
        Log.Info("DynamicJobAllocation: AdjustJobSlots called!");
        
        var query = EntityQueryEnumerator<StationJobsComponent>();
        if (!query.MoveNext(out var stationUid, out var stationJobs))
        {
            Log.Warning("DynamicJobAllocation: Could not find a station with jobs!");
            return;
        }

        // Count players who are actually in the game (not in lobby)
        var playerCount = _playerManager.NetworkedSessions.Count(x => x.AttachedEntity != null);
        
        Log.Info($"DynamicJobAllocation: Player count = {playerCount}");

        // Calculate how many total slots we want
        int desiredTotalSlots;
        
        // At 0-9 players, set all jobs to 0
        if (playerCount < 10)
        {
            desiredTotalSlots = 0;
            Log.Info($"DynamicJobAllocation: Setting {component.MercenaryJob} to 0 total slots (less than 10 players)");
        }
        else
        {
            // Calculate slots based on percentages (rounded up)
            desiredTotalSlots = (int)Math.Ceiling(playerCount * component.MercenaryPercentage);
            
            // Apply caps
            desiredTotalSlots = Math.Min(desiredTotalSlots, component.MercenaryCap);
        }
        
        // Get the current and max slots for this job
        var jobs = _stationJobs.GetJobs(stationUid);
        var currentFilled = 0;
        var currentMax = 0;
        
        if (jobs.TryGetValue(component.MercenaryJob, out var jobSlot))
        {
            currentMax = jobSlot ?? 0;
            // Count how many players currently have this job
            var allPlayers = _playerManager.Sessions;
            foreach (var session in allPlayers)
            {
                if (session.AttachedEntity != null)
                {
                    if (_jobs.MindTryGetJob(session.AttachedEntity.Value, out var jobPrototype) && 
                        jobPrototype.ID == component.MercenaryJob)
                    {
                        currentFilled++;
                    }
                }
            }
        }
        
        // Calculate available slots (can't be negative)
        var availableSlots = Math.Max(0, desiredTotalSlots - currentFilled);
        
        Log.Info($"DynamicJobAllocation: Setting {component.MercenaryJob} - Desired total: {desiredTotalSlots}, Currently filled: {currentFilled}, Setting available to: {availableSlots}");

        // Set the job slots to the available amount
        _stationJobs.TrySetJobSlot(stationUid, component.MercenaryJob, availableSlots);
    }
}