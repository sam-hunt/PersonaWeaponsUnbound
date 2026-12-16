# TODOs

## Pre-release checks

- Customize gizmo (now a comp, was a patch): shows once on a lone selected persona weapon and on a base weapon with a persona variant, not on other weapons or items, and still works after a main-menu language switch. Check an existing save as well as a new one, and with UWU loaded beside it.
- Confirm and Reset stay grey on an untouched weapon, after staging and un-staging a trait on a base weapon, and on an untouched relic. Renaming a relic by changing a trait still writes the relic's name, and Reset keeps it.
- With discovered traits only, a persona weapon in an outfit stand or a loaded transporter unlocks its traits. One in an unopened casket does not.
- Cancel, Reset, Confirm and Randomize show the game's wording in a non-English language.

## Ports from Unique Weapons Unbound

Scanned 2026-12-16 up to UWU `10ea930`. Hashes are UWU commits. Not applicable: `17ecc03`, `c4630c5`, `fc2f28a`, `88347e3`.

- **English player text pass** (`a50da89`, translations `15828b7`): bring every string in line with `l10n/languages/English.md`, then retranslate the changed keys in all nine languages (cheap subagents, scoped key list).
  - Wording to replace: "weapon def conversion", "haul plan", "float menu", "pool", "See log", "pawn" for colonist, and materials or resources for ingredients.
  - Player text tells (waived at v1.4.3, 2026-12-11): `check-translations.py --strict` exits 1 on 10 `[player text]` warnings in 9 English tooltips. Semicolons in `PWU_Enable{Monosword,Plasmasword,Zeushammer}RecipeDesc`, `PWU_PersonaCoreRecipeComponentCostDesc`, `PWU_RestrictTraitsToDiscoveredDesc`, `PWU_IntegrateVpweCustomizationDesc`. Parenthetical asides in `PWU_EnforceMaxTraitLimitDesc`, `PWU_FirstTraitCostsPersonaCoreDesc`, `PWU_TraitChangeBaseComponentCostDesc`, `PWU_IntegrateVpweCustomizationDesc`. Must be gone before the next release's strict gate.
- **Settings window parity** (`3051020`, `3a22f77`, `81939a9`, `84f713b`): locked rows instead of hidden ones, each default in its tooltip read from a fresh `PWU_Settings` (replacing the hard-coded default checks in `PWU_Mod.cs`), rows indented under their headings, even spacing. The "Settings window" findings below are part of this.
- **Free instant customize for dev god mode** (`4218858`, `5ee1803`): a separate iconless DEV: gizmo beside the real one, and the per-op weapon mutation moved out of `JobDriver_CustomizeWeapon` into a shared applier. PWU's bond, memory wipe and VPWE restyle ops need care.
- **Trait limit by quality** (`cd03968`, `10ea930`): decide the design first. UWU's 0 to 4 scale does not fit PWU's cap, which follows `CompBladelinkWeapon.TraitsRange` (2 in vanilla, changed by More Persona Traits).

## Workshop

- **Japanese Workshop page punctuation:** `.steamworkshop/Description/Japanese.txt` ends sentences with `。` where the rest of the family follows vanilla ja's ASCII `.` and `,` (`l10n/languages/Japanese.md`); convert it in a clean session

## Features

- Negative thoughts on memory ops?
- Multiplayer support?

## Settings window

Findings against the family's settings window rules (`~/dev/RimworldModTemplate`, `Source/<version>/Settings/CLAUDE.md`).

- **VEF texture customization section hidden** unless the VPWE/VEF surface resolves (`Source/1.6/Core/PWU_Mod.cs:315`): show it disabled, forced off, requirement stated.
- **Expertise radio option hidden without Vanilla Skills Expanded** (`PWU_Mod.cs:468`): show it disabled with the requirement.
- **"(Vanilla Skills Expanded)" suffix shows only while VSE is active** (`PWU_UI.xml:218-219`): decide whether it is attribution (keep) or a requirement (show only while unmet); the name is uncoloured either way.
- **Mod names uncoloured in tooltips** (`PWU_UI.xml:143`, `:252`, `:253`: VEF, VPWE, VRE - Archons): pick colours.
