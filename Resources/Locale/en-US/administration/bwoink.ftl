bwoink-user-title = Admin Message

bwoink-system-starmute-message-no-other-users = *System: Nobody is available to receive your message. Try pinging Game Admins on Discord.

bwoink-system-messages-being-relayed-to-discord =
    All messages are relayed to game administrators via Discord.
    Issues may be handled without a response.

bwoink-system-introductory-message =
    Please describe the issue that you have encountered in detail. Assume that the game administrator who is resolving the problem does not have first-hand knowledge of what has occurred.
    Please do not ask for special events or punishments for other players.
    Any bugs and other related issues should be reported through Discord or Github.
    Misuse of this message system may result in disciplinary action.

bwoink-system-typing-indicator = {$players} {$count ->
[one] is
*[other] are
} typing...

admin-ahelp-admin-only = Admin Only
admin-ahelp-admin-only-tooltip = If checked, then the message won't be visible for the player,
    but will be visible for other admins and still will be Discord relayed.

admin-bwoink-play-sound = Bwoink?

bwoink-title-none-selected = None selected

bwoink-system-rate-limited = System: you are sending messages too quickly.
bwoink-system-player-disconnecting = has disconnected.
bwoink-system-player-reconnecting = has reconnected.
bwoink-system-player-banned = has been banned for: {$banReason}

bwoink-message-admin-only = (Admin Only)
bwoink-message-silent = (S)
bwoink-message-triage = Triage: {$category}

bwoink-auto-reply-ship-saving-loading = Auto-reply: this looks like a ship save/load issue. Please include the ship name, location, and whether restoring from backup worked.
bwoink-auto-reply-ship-knotting-collision-spawn = Auto-reply: this sounds like a ship collision/spawn issue. Please include both ship names, your sector/coords, and whether either ship was moving.
bwoink-auto-reply-lost-items-gear = Auto-reply: this looks like missing item/gear. Please list what was lost, when it happened, and whether it occurred after a crash/reconnect.
bwoink-auto-reply-lag-server-performance = Auto-reply: this looks like lag/performance trouble. Please include when it started, whether it is ongoing, and what you were doing when lag spiked.
bwoink-auto-reply-flatpack-unpacking = Auto-reply: this seems to be a flatpack/unpacking issue. Please include the flatpack type, exact error text, and available nearby space.
bwoink-auto-reply-ship-ftl-movement = Auto-reply: this looks like ship movement/FTL trouble. Please include current ship status, thruster/engine state, and what command you used.
bwoink-auto-reply-admin-spawn-custom-request = Auto-reply: this appears to be a custom/admin request. Please clearly state what you are requesting and why it is needed.
bwoink-auto-reply-chemistry-reagents = Auto-reply: this looks like a chemistry/reagent issue. Please include reagent names, quantities, machine used, and the exact result you got.
bwoink-auto-reply-expedition = Auto-reply: this appears to be expedition-related. Please include expedition name, objective state, and whether anyone else is also stuck.
bwoink-auto-reply-spawn-location = Auto-reply: this looks like a bad spawn location. Please include where you spawned and where you expected to spawn.
bwoink-auto-reply-ship-deed-id = Auto-reply: this seems related to ship deed/ID linking. Please include your ship name and what action caused the deed/ID mismatch.
bwoink-auto-reply-trait-loadout = Auto-reply: this looks like a trait/loadout issue. Please include your selected loadout/trait and what you actually spawned with.
bwoink-auto-reply-protogen-borg-surgery = Auto-reply: this appears to involve protogen/borg surgery. Please include the body state, surgery step, and exact symptom.
bwoink-auto-reply-ui-hotkey-action-bar = Auto-reply: this looks like a UI/hotkey issue. Please include which control is failing and whether relogging changed anything.
bwoink-auto-reply-npc-vent-critter-monster = Auto-reply: this sounds like an NPC/monster behavior issue. Please include the entity type and what unexpected behavior occurred.
bwoink-auto-reply-self-antag-rule = Auto-reply: this appears rule-related. Please include a brief timeline of events and the players involved.
bwoink-auto-reply-antag-objective = Auto-reply: this appears to be an objective issue. Please include objective text and what part failed (spawn/update/completion).
bwoink-auto-reply-time-transfer = Auto-reply: this looks like a time transfer request. Please include source character/account details and destination target.

# Triage shortcut bar (admin-side bwoink panel).
bwoink-triage-suggested-prefix = Suggested:
bwoink-triage-action-player-panel = Player Panel
bwoink-triage-action-respawn = Respawn
bwoink-triage-action-follow = Follow
bwoink-triage-action-notes = Notes
bwoink-triage-action-inspect-ships = Inspect Ships
bwoink-triage-ship-inspect-error = Ship inspection failed.
bwoink-triage-ship-inspect-none = No ships found for this player.
bwoink-triage-ship-inspect-header = Ships ({$count}):
bwoink-triage-action-snapshot = Snapshot
bwoink-triage-snapshot-error = Snapshot failed.
bwoink-triage-snapshot-header = Player snapshot:

# Banking management (admin-side)
bwoink-triage-action-banking = Banking
bwoink-triage-popup-banking-title = Banking Management
bwoink-triage-banking-error = Unable to retrieve bank information.

bwoink-banking-window-title = Bank Account: {$name}
bwoink-banking-balance-label = Current Balance:
bwoink-banking-amount-label = Amount:
bwoink-banking-reason-label = Reason:
bwoink-banking-reason-placeholder = Admin adjustment reason (optional)
bwoink-banking-add-button = Add Money
bwoink-banking-remove-button = Remove Money
bwoink-banking-close-button = Close
bwoink-banking-invalid-amount = Please enter a valid positive amount.
bwoink-banking-sending = Processing...
bwoink-banking-success = Balance updated successfully.
bwoink-banking-error-send = Failed to send request. Please try again.
bwoink-banking-error-result = Error: {$error}
bwoink-banking-not-supported = Balance modifications are managed through in-game bank ATMs for game integrity.
