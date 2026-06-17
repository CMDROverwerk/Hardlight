using Content.Client._Common.Consent;
using Content.Shared._Common.CCVar;
using Content.Shared._Common.Consent;
using Content.Shared.StatusIcon;
using Content.Shared.StatusIcon.Components;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Client.Overlays;

public sealed class ShowNonconIconsSystem : EntitySystem
{
    [Dependency] private readonly IClientConsentManager _consentManager = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!;

    private sealed class NonconToggles(PlayerConsentSettings playerConsentSettings)
    {
        public bool NonconConsentToggle => playerConsentSettings.Toggles.ContainsKey("NonconIcon");
        public bool NonconAggressorToggle => playerConsentSettings.Toggles.ContainsKey("NonconAggressor");
        public bool NonconVictimToggle => playerConsentSettings.Toggles.ContainsKey("NonconVictim");
    }


    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ConsentComponent, GetStatusIconsEvent>(OnGetStatusIconsEvent);
    }

    private void OnGetStatusIconsEvent(Entity<ConsentComponent> ent, ref GetStatusIconsEvent ev)
    {
        if (!_consentManager.HasLoaded)
            return;

        // Mutual opt-in: the local viewer must want to see the icon, and the target must want to display it.
        var viewerToggles = new NonconToggles(_consentManager.GetConsentSettings());
        var targetToggles = new NonconToggles(ent.Comp.ConsentSettings);

        if (!viewerToggles.NonconConsentToggle)
            return;

        ProtoId<SecurityIconPrototype>? iconId =
            (targetToggles.NonconAggressorToggle, targetToggles.NonconVictimToggle) switch
            {
                (false, false) => (ProtoId<SecurityIconPrototype>?)null,
                (true, false) => "NonconIconAggressor",
                (false, true) => "NonconIconVictim",
                (true, true) => "NonconIconEither",
            };

        if (iconId == null)
            return;
        if (_prototype.TryIndex<NonconIconPrototype>(iconId, out var iconPrototype))
            ev.StatusIcons.Add(iconPrototype);
    }
}
