# TODOs

## Pre-release checks

- Customize gizmo (now a comp, was a patch): shows once on a lone selected persona weapon and on a base weapon with a persona variant, not on other weapons or items, and still works after a main-menu language switch. Check an existing save as well as a new one, and with UWU loaded beside it.
- Confirm and Reset stay grey on an untouched weapon, after staging and un-staging a trait on a base weapon, and on an untouched relic. Renaming a relic by changing a trait still writes the relic's name, and Reset keeps it.
- With discovered traits only, a persona weapon in an outfit stand or a loaded transporter unlocks its traits. One in an unopened casket does not.
- Cancel, Reset, Confirm and Randomize show the game's wording in a non-English language.
- Mod settings window (reworked 2026-12-16, not yet seen in-game): rows sit one step in from their headings with even gaps, the cost table lines up with them, and every checkbox and slider tooltip ends with its default (enabled in green, disabled in red).
- Locked settings rows: without Vanilla Expanded Framework, "Enable the Texture tab" is grey, unticked and ends "(requires Vanilla Expanded Framework)" in orange. Without Vanilla Skills Expanded, the expertise radio is grey and ends "(requires Vanilla Skills Expanded)" in yellow, and with it but without Ideology the hacking one ends "(requires Ideology)". With the mods active the suffixes are gone and the rows work. A stored choice survives the mod being removed and added back.
- Job strings in the inspect pane start with a capital ("Customizing ...") although the English is now lowercase.
- Dev god-mode edit (ported from UWU `4218858` and `5ee1803` on 2026-12-16, built and unit-tested only): with dev mode and god mode on, a ground weapon shows an iconless "DEV: Customize" gizmo after the real one, alone on a weapon whose real gizmo is hidden, and not in a multi-select. Its dialog shows no costs, lists undiscovered traits, and Confirm applies at once. Check base to persona and back (selection and the forbidden flag follow the new weapon, a VPWE skin is kept), a rename, a restyle, both memory wipes, and a bonded weapon reverted to base (warning first, then the bond is gone from the pawn). Run it on a weapon a colonist is mid-customizing: that job stops, and after a bond wipe the pawn does not re-equip it.
- Real job flow after the applier refactor (same port, no test covers it): add and remove traits across the base and persona boundary with a rename, a restyle and each memory wipe, and confirm costs are paid, the persona core refund arrives, and a pawn who wore the weapon leaves it on the bench after a bond wipe.

## Ports from Unique Weapons Unbound

Scanned 2026-12-16 up to UWU `10ea930`. Hashes are UWU commits. Not applicable: `17ecc03`, `c4630c5`, `fc2f28a`, `88347e3`.

- **Trait limit by quality** (`cd03968`, `10ea930`): decide the design first. UWU's 0 to 4 scale does not fit PWU's cap, which follows `CompBladelinkWeapon.TraitsRange` (2 in vanilla, changed by More Persona Traits).

## Workshop

- **English Workshop page wording** (UWU `ede8bd0`): `.steamworkshop/Description/English.txt` still says "AI persona core" and "sole-trait restrictions" where the game text now says persona core and lone trait. Reword it, then carry the change into the nine translated pages.
- **Japanese Workshop page punctuation:** `.steamworkshop/Description/Japanese.txt` ends sentences with `。` where the rest of the family follows vanilla ja's ASCII `.` and `,` (`l10n/languages/Japanese.md`); convert it in a clean session

## Features

- Negative thoughts on memory ops?
- Multiplayer support?

## Localization

Left over from the 2026-12-16 update pass, each outside that pass's key list.

- **Simplified Chinese says 定制 for customize** throughout, where `l10n/languages/ChineseSimplified.md` asks for 自定义. The research label 智能人格定制 is a recorded coinage, so decide whether the rule or the glossary gives way before touching the labels.
- **Japanese and Simplified Chinese surcharge threshold label** (`PWU_TraitChangeQualitySurchargeThreshold`) reads as the quality the surcharge starts at. The threshold is the highest quality that pays none, as the tooltip now says.
- **Japanese quote styles are mixed**: the new strings quote UI elements with ASCII quotes per `l10n/languages/Japanese.md`, and `PWU_NoTraitsAfterHideNegative` still uses 「」.
- **German Sweep mode is Sammelgang here and Sammelnd in UWU.** Pick one for the family.
- **Family colour table**: add Vanilla Expanded Framework (`ColorLibrary.Orange`) and Vanilla Persona Weapons Expanded (`ColorLibrary.Turquoise`), picked 2026-12-16, to `~/dev/RimworldModTemplate/Source/1.7/Settings/CLAUDE.md`.
