# 4.0.0

- NuageRoles is now a maintained fork of REPO Roles Classic.
- Updated the packaged assets with a recreated `NuageRoles_assets` bundle.
- Fixed Engineer item charging so stamina cost and stamina regeneration work correctly.
- Added new config options for role balancing, Mage spells, Engineer stamina behavior, role selection, enabled roles, and NuageRoles keybinds.

# 3.1.2

- Bound custom upgrade activation events on spawned runtime instances instead of the loaded prefab asset.
- Re-enabled custom upgrade toggles once purchased in the shop and marked upgrade items as physical shop items.

# 3.1.1

- Rewired role upgrades through REPOLib callbacks while preserving the Classic saved stat keys.
- Created a runtime placeholder for missing upgrade `Particle Effects` children so clean prefabs can still register in the shop.

# 3.1.0

- Integrated the successful REPO Roles CE fork as NuageRoles.
- Added the recreated `NuageRoles_assets` bundle and Unity source project.
- Removed the failed previous rewrite/runtime asset generation approach.
