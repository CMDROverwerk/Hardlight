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

# Auto-reply templates are now authored by admins via the AHelp tab; no defaults shipped.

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
bwoink-triage-popup-close = Close
bwoink-triage-popup-ships-title = Ship Inspection
bwoink-triage-popup-snapshot-title = Player Snapshot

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
bwoink-banking-confiscate-button = Confiscate all for CC
bwoink-banking-confiscate-confirm = Seize for Colonial Command?
bwoink-banking-confiscate-tooltip = Drains the player's entire bank balance to zero. Funds are deemed reclaimed by NT Colonial Command for "asset reallocation".
bwoink-banking-confiscate-reason-default = Assets reallocated by Colonial Command audit
bwoink-banking-confiscate-nothing = Account already empty - Colonial Command finds nothing to seize.
bwoink-banking-close-button = Close
bwoink-banking-invalid-amount = Please enter a valid positive amount.
bwoink-banking-sending = Processing...
bwoink-banking-success = Balance updated successfully.
bwoink-banking-error-send = Failed to send request. Please try again.
bwoink-banking-error-result = Error: {$error}
bwoink-banking-not-supported = Balance modifications are managed through in-game bank ATMs for game integrity.
bwoink-banking-audit-no-reason = no reason given
bwoink-banking-audit-add = [Banking] Deposited {$amount} spesos. New balance: {$balance}. Reason: {$reason}
bwoink-banking-audit-remove = [Banking] Withdrew {$amount} spesos. New balance: {$balance}. Reason: {$reason}
bwoink-banking-audit-confiscate = [Banking] Confiscated {$amount} spesos for Colonial Command (account drained). Reason: {$reason}
