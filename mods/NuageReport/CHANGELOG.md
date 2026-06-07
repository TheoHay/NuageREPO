# Changelog

## 1.0.0

- Initial public release of NuageReport.
- Add host-authoritative run recap recording for normal R.E.P.O. levels.
- Add an in-game tabbed report menu, opened with `O` by default.
- Summarize spawned, extracted, missed, damaged, and destroyed valuables, including value lost.
- Track monster-loot orbs, cosmetic objects, player contributions, player damage, monster damage, and monster kills where the host can observe them.
- Export completed reports as summary JSON under the game's persistent user data folder, with `General.EnableJsonOutput` available to disable disk output.
- Share completed host reports with clients that also have NuageReport installed.
- Add an optional live report tab and optional live report sync for modded clients.
- Provide a clean 1.0 config surface for recording, JSON output, live reports, keybinds, multiplayer sharing, cart confirmation timing, and diagnostics.
- Keep diagnostics logging disabled by default, with opt-in hook and recorded-event logs for troubleshooting.
