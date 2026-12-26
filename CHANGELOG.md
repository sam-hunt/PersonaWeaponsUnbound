# Changelog

All notable changes to Persona Weapons Unbound will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

<!-- Entries are short one-liners ready to paste as Steam Workshop change notes: what changed for the player, no rationale, no def names, no sub-bullets. -->

## [1.5.0] - 2026-12-26

### Added

- Every setting's tooltip now shows its default.
- Dev mode: a free, instant customize button in god mode.

### Changed

- English text reworded throughout to read like the base game, with all nine translations updated.
- Settings that need another mod now show locked with the requirement named, where they used to be hidden.
- Mod settings rows are indented under their headings and evenly spaced.
- Customization dialog buttons now use the game's own translations.
- The Customize persona button on weapons is now delivered more efficiently.

### Fixed

- Confirm stays disabled until something has actually changed.
- Weapons in outfit stands, transporters and other containers you own now count as discovered.
- Resetting a relic's customization no longer changes the name shown.
- Grammar and wording corrections in all nine translations.

## [1.4.3] - 2026-12-11

### Changed

- Smaller download, with no change to content or visuals.

### Fixed

- Traders no longer arrive with empty stock when another mod removes techprints.

## [1.4.2] - 2026-10-18

### Changed

- Preview image badge updated to RimWorld 1.7.

## [1.4.1] - 2026-10-16

### Changed

- Hardened the customization dialog so an error inside it no longer breaks the rest of the UI.
- Preview now uses the game's own icon renderer.
- Reset button now uses vanilla's translated "Restore defaults" label.

## [1.4.0] - 2026-10-15

### Added

- RimWorld 1.7 support.

## [1.3.0] - 2026-10-06

### Added

- Optional skill check for customization (off by default).
- Skill check skill: Intellectual (default) or Crafting.
- Skill check subject: the customizing pawn, or the best colonist on the map or anywhere.
- Skill requirement: recipe, tech level, flat minimum, or VSE hacking or weaponsmithing expertise.

### Changed

- RimWorld Multiplayer marked incompatible: client-local cost settings can desync.

### Fixed

- Customization keeps working after switching language mid-session.
- Trait tooltip stat rows show raw modifiers; +3 melee hit chance no longer shows as +300%.

## [1.2.1] - 2026-10-04

### Changed

- The persona core recipe setting now shows its restart requirement upfront.

## [1.2.0] - 2026-10-03

### Added

- Traditional Chinese localization. Machine-assisted, grounded against the vanilla translation; corrections from native speakers are welcome.
- Sharper customize gizmo icon.

### Changed

- Toggling the persona core recipe now takes effect after a game restart; its component cost and skill sliders still apply live.

### Fixed

- Research tree mods no longer list the persona core recipe under machine persuasion while the recipe is disabled.

## [1.1.1] - 2026-08-07

### Fixed

- Labels read lowercase mid-sentence, matching vanilla.
- Multi-weapon selection no longer shows a merged customize gizmo.
- Customize gizmo costs much less per frame.
- Hardened the variant preview against destroyed Unity materials.

## [1.1.0] - 2026-07-31

### Added

- Localization in eight new languages: Russian, Simplified Chinese, Japanese, Korean,
  German, Spanish, French, and Brazilian Portuguese. Machine-assisted with terminology
  grounded against the vanilla translations; corrections from native speakers are welcome
- Optional AI persona core recipe at the fabrication bench, gated on vanilla's machine
  persuasion research. Off by default, with configurable component cost and Crafting
  skill requirement
- Info card buttons in the customization dialog, one for the weapon as it stands and one
  for the weapon as staged, for comparing full before/after stats

## [1.0.0] - 2026-07-18

### Added

- Initial release. Fork of [Unique Weapons Unbound](https://github.com/sam-hunt/UniqueWeaponsUnbound) retargeted at Royalty's bladelink/persona weapons (monosword, plasmasword, zeushammer)
- Customize persona weapons at the fabrication bench: add and remove bladelink traits, with full vanilla validation (max trait count, exclusion tags, sole-trait rules)
- Convert base weapons to their persona variant by adding a first trait (installs an AI persona core), and revert to base by removing the last trait (refunds the core)
- Reprogramming cost model: every trait change past the first/last costs advanced components, scaling with weapon quality above a configurable threshold; no refunds on removal
- Configurable whether adding the first trait (and removing the last) costs a persona core; when disabled, those changes cost advanced components like every other trait change
- Rename the persona using vanilla's bladelink namer or a custom name; Ideology relic names stay locked
- Single "Bladelink Customization" research project gates customization, the crafting recipes below, and an Empire-sourced techprint requirement (count configurable, 0 disables it, no restart needed)
- Craftable base monosword, plasmasword, and zeushammer recipes at the fabrication bench, each individually toggleable
- Optional trait discovery progression: only offer traits seen on persona weapons held by the colony, in caravans, or on hostiles (no persistent save state)
- Three customization entry points: weapon gizmo, workbench right-click, and ground weapon right-click
- Sweep and Thorough haul planners for gathering customization ingredients in fewer trips, alongside the vanilla-equivalent Sequential fallback
- Mod settings panel: persona cost sliders with a live cost table, techprint count, recipe toggles, minimum quality gate, trait limit/sole-trait enforcement, discovery progression, and ground-menu toggle
- Coexists cleanly with Unique Weapons Unbound (disjoint packageId, Harmony ID, assembly, namespaces, defNames, and localization keys; complementary trait filters — UWU handles Odyssey unique weapons, PWU handles Royalty persona weapons)
- VEF recipe-inheritance benches (e.g. VFE's compact fabrication bench) are recognized as customization benches automatically
- Deep Vanilla Persona Weapons Expanded / Vanilla Expanded Framework integration: preserves composed weapon skins across persona conversion and dialog previews, adds a Texture tab to PWU's customization dialog for editing appearance parts directly (suppressing VEF's redundant float-menu entry), and links cross-mod persona weapons to their base by reused art when defName conventions don't match

[1.5.0]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.5.0
[1.4.3]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.4.3
[1.4.2]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.4.2
[1.4.1]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.4.1
[1.4.0]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.4.0
[1.3.0]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.3.0
[1.2.1]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.2.1
[1.2.0]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.2.0
[1.1.1]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.1.1
[1.1.0]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.1.0
[1.0.0]: https://github.com/sam-hunt/PersonaWeaponsUnbound/releases/tag/v1.0.0
