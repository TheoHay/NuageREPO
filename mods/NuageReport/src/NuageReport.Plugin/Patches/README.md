# Harmony patches

Add patches here only after confirming current R.E.P.O. method names/signatures in the installed game assemblies.

Recommended patch groups:

- `RunLifecyclePatches.cs`: level start/end/shop transitions.
- `ValuableLifecyclePatches.cs`: value assignment, discovery, break/destroy/extract.
- `CartDetectionPatches.cs`: cart membership polling or cart update hook with debounce.
- `PlayerAttributionPatches.cs`: holder/last-holder tracking, marked medium/low confidence.

Keep each patch small. Patches should convert game objects into core model events and send them to `NuageReportPlugin.Recorder`; aggregation belongs in `NuageReport.Core`.
