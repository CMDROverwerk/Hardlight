using Content.Client._Common.Consent;
using Content.Shared._Common.Consent;
using Content.Shared.StatusIcon;
using Content.Shared.StatusIcon.Components;
using Robust.Shared.Prototypes;

namespace Content.Client.Overlays;

public sealed class ShowNonconIconsSystem : EntitySystem
{
    [Dependency] private readonly IClientConsentManager _consentManager = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;

    private static readonly ProtoId<ConsentTogglePrototype> NonconConsentToggle = "NonconIcon";
    private static readonly ProtoId<ConsentTogglePrototype> NonconAggressorToggle = "NonconAggressor";
    private static readonly ProtoId<ConsentTogglePrototype> NonconVictimToggle = "NonconVictim";

    // Default red marker (also used when only Aggressor is selected, or when neither role is selected for backwards compat).
    private static readonly ProtoId<SecurityIconPrototype> NonconStatusIcon = "NonconIcon";
    private static readonly ProtoId<SecurityIconPrototype> NonconStatusIconVictim = "NonconIconVictim";
    private static readonly ProtoId<SecurityIconPrototype> NonconStatusIconEither = "NonconIconEither";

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
        var viewerToggles = _consentManager.GetConsentSettings().Toggles;
        var targetToggles = ent.Comp.ConsentSettings.Toggles;

        if (!viewerToggles.ContainsKey(NonconConsentToggle) ||
            !targetToggles.ContainsKey(NonconConsentToggle))
        {
            return;
        }

        // Pick marker color based on the TARGET's selected role(s).
        // Aggressor = red, Victim = blue, Both = purple (either), neither set = red (legacy default).
        var aggressor = targetToggles.ContainsKey(NonconAggressorToggle);
        var victim = targetToggles.ContainsKey(NonconVictimToggle);

        ProtoId<SecurityIconPrototype> iconId;
        if (aggressor && victim)
            iconId = NonconStatusIconEither;
        else if (victim)
            iconId = NonconStatusIconVictim;
        else
            iconId = NonconStatusIcon; // aggressor-only OR neither (legacy default = red)

        if (_prototype.TryIndex<SecurityIconPrototype>(iconId, out var iconPrototype))
            ev.StatusIcons.Add(iconPrototype);
    }
}