# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Persona Weapons Unbound** (PWU) is a RimWorld 1.6 and 1.7 mod that allows players to customize Royalty's bladelink/persona weapons — add/remove persona traits, rename, and convert base weapons to/from their persona variants. Requires the Harmony mod and the Royalty DLC.

This repo is a fork of **Unique Weapons Unbound** (UWU, Odyssey unique weapons), carrying its git history. Design: `Docs/DESIGN.md`. Conversion spec: `Docs/Specs/PERSONA_FORK.md`. Bladelink internals research: `Docs/Research/BLADELINK_WEAPONS.md`.

## Build Commands

```bash
# Build the mod (outputs to 1.6/Assemblies/ AND atomically redeploys to the RimWorld Mods folder)
dotnet build PersonaWeaponsUnbound.sln -c Release

# Build only the main project (also triggers the deploy)
dotnet build Source/1.6/PersonaWeaponsUnbound.csproj

# Clean build artifacts
dotnet clean PersonaWeaponsUnbound.sln

# Override RimWorld install path
RIMWORLD_PATH="/path/to/RimWorld" dotnet build PersonaWeaponsUnbound.sln -c Release
# Or: dotnet build -p:RimWorldPath="/path/to/RimWorld"
```

The build compiles against the `Krafs.Rimworld.Ref` NuGet package (pinned to the final 1.6 build, `1.6.4871`) everywhere, locally and in CI; the local RimWorld install is never referenced, only deployed to and decompiled. The install path (auto-detected on Windows/Linux/Mac including WSL targeting a Windows install, or `RIMWORLD_PATH`) decides only whether the build deploys, gated on the game's `Mods/` folder existing so it works on the 1.6 Unity layout and the flat 1.7 Waylith layout alike. For api inspection (monodis, ilspycmd etc), the local installation is the source of truth, but its assembly is whichever Steam branch is installed (now 1.7), so a decompile-verified call path recorded against 1.6 should say which version it was verified on, and say so again if a re-verification on 1.7 differs. The `rimworld-logs` skill has the per-version paths.

### Deployment

Every local build auto-deploys into the RimWorld `Mods/` folder (when a local install is detected) — no separate clean/copy step. The `StageMod` target in `Source/1.6/PersonaWeaponsUnbound.csproj` is the **single source of truth** for what ships: it wipes the target dir and recopies a whitelist of runtime file types, so deleted/renamed files never linger. To change what ships, edit its `_ModFiles` ItemGroup. After the copy it rewrites every staged `.xml` without its comments (the inline `StripXmlComments` task beside it); the repo files are untouched, and everything that reads XML from disk (the translation checker, the probe, the tests) reads the repo, while the smoke test boots the stripped copy. CI (`.github/workflows/release.yml`) and the local Stop hook both reuse this target, so the release zip can't drift from the local deploy, and the Steam upload is this same local deploy, so it ships stripped too.

A tracked Stop hook (`.claude/hooks/sync-mod.sh`, wired by the tracked `.claude/settings.json`; `settings.local.json` stays local for personal permissions) rebuilds + redeploys after any turn that touched mod source/content and logs to `$TMPDIR/PersonaWeaponsUnbound-build.log`. The script is byte-identical across the mod family and derives the solution, project folder and mod name itself, so change it in the template and copy it verbatim, never per repo. It bails when no RimWorld install is found, so CI and contributors without the game are unaffected. Its `find` watch list must cover every content root `StageMod` ships (root, any version folder, and the compat roots `Mods/` and `*/Mods/`), or edits under a missed root silently stop redeploying.

**Release tags:** `vX.Y.Z` stable releases and `vX.Y.Z-rc.N` candidates (the `v*.*.*` trigger matches both). A candidate is a GitHub prerelease with the staged zip: no CHANGELOG section, never uploaded to the Workshop, and its suffix lives only in `modVersion` and `AssemblyInformationalVersion` (`AssemblyVersion`/`AssemblyFileVersion` stay `X.Y.Z.0`); `release.yml` treats any suffixed tag as a prerelease to match, and the `/release` skill (step 7 especially) encodes the scheme, so change them together.

**WSL Setup:** Requires `RIMWORLD_PATH` env var in `~/.bashrc` pointing to the Windows RimWorld install (e.g., `/mnt/c/Program Files (x86)/Steam/steamapps/common/RimWorld`). The test suite's 1.6 runtime assemblies come from `~/.local/share/RimWorld-1.6/Managed` by default, or `RIMWORLD_MANAGED_1_6` (see Tests).

### Tests

xUnit suite under `Tests/1.6/` (a separate project, never shipped). Run natively with `dotnet test Tests/1.6/PersonaWeaponsUnbound.Tests.csproj` — vstest hosts the net472 suite through Mono on Linux/WSL (requires `mono` on PATH). Debug builds don't redeploy (`DeployToModFolder` is Release-gated). CI builds the suite but can't run it (tests need a live RimWorld install; the Krafs ref assemblies are compile-only). The release skill runs the suite and a Release build as its first gate.

The suite loads the game's real 1.6 runtime assemblies (Krafs's reference-only stubs cannot be loaded at run time). The Tests csproj resolves their folder in order: `RIMWORLD_MANAGED_1_6`, then a 1.6 install's `<Data>/Managed/`, then the frozen copy at `~/.local/share/RimWorld-1.6/Managed` (its README.txt records provenance). A 1.7 install has no 1.6 assemblies at all, so on 1.7 the frozen copy is the only source; without one the build still succeeds on the Krafs fallback but every test fails with `TypeLoadException` on Assembly-CSharp, and that fallback run overwrites any real DLLs an earlier build had copied into the test bin.

**Startup smoke test (pre-release):** `python3 Scripts/integration-smoke-test.py` (game closed) boots PWU plus its integration mods (VEF, VPWE) and family siblings on a pinned list, then classifies Player.log errors by origin and fails on anything attributed to PWU or an integration seam. Run before every release (wired into the release skill); thin shim over the shared engine in `l10n/smoke/` (born from the BetterTradersGuild v1.1.0 CWTL incident).

## Architecture

### Entry Point

`Source/1.6/Core/ModInitializer.cs` - Static constructor with `[StaticConstructorOnStartup]` auto-patches via Harmony attribute discovery. Harmony ID: `shunter.personaweaponsunbound` (must never collide with the UWU sibling mod's Harmony ID — the two mods are designed to coexist).

### Key Patterns

**Harmony Patching:** Attribute-discovered patches (`[HarmonyPatch]`) plus one manually registered patch (the VEF `CompGraphicCustomization.CompFloatMenuOptions` postfix in `ModInitializer`). Patches are organized by target class in subdirectories under `Source/1.6/`.

**Patch-timing hazard (other mods' methods):** applying a Harmony detour JIT-compiles the target method, which runs its declaring type's static ctor — done before defs load, a target cctor that resolves defs breaks permanently (the BetterTradersGuild v1.1.0 CWTL incident). This repo patches from `ModInitializer`'s `[StaticConstructorOnStartup]` ctor (post-defs), which guards the VEF foreign-target patch; that placement is load-bearing — never move `PatchAll()` or the manual `Patch()` onto the `Mod` constructor path. Worked example of deferring foreign-target patches when ctor-time patching is required: BetterTradersGuild's `Core/DeferredModPatches.cs`.

**Mod-active checks from C#:** always `ModDetection.IsActive(packageId)` (`Utilities/ModDetection.cs`), never `ModsConfig.IsActive(string)`: the latter is an exact match on the stored ids, and when a packageId is installed both locally and from the Workshop, the Workshop copy is stored with a `_steam` postfix, so the exact match misses it whenever that copy is the active one (a Workshop-only install keeps the plain id; decompile-verified in `ModLister.TryAddMod` on 1.6 and 1.7). The engine's own `MayRequire`/`IfModActive` gates are postfix-tolerant, so XML never had the problem.

**Customize gizmo is a startup-injected comp (`Comps/CompCustomizeGizmo.cs`):** the ground-weapon gizmo comes from our own `ThingComp` overriding `CompGetGizmosExtra`, not a Harmony patch. Its `CompProperties` is not in XML: `PWU_Startup.Run` appends it to every def in `WeaponRegistry.AllCustomizableDefs` right after the registry is built, because "has a persona variant" is computed and XPath cannot express it. Consequences: a weapon def outside the registry never shows the gizmo (so the dev-mode "no persona variant" reason is right-click only), the injection must stay idempotent and per-load like everything else in `Run`, and the comp must never scribe anything (vanilla rebuilds comps from `def.comps` on load, which is what keeps the mod safe to add and remove).

**One applier, two hosts (`Utilities/CustomizationApplier.cs`):** what a `CustomizationSpec` op does to the weapon Thing (trait add/remove, the base<->persona conversion at the 0<->1 trait boundary with its bond severing and VPWE skin carry-over, rename, memory wipe, restyle) lives only in `CustomizationApplier`. `JobDriver_CustomizeWeapon` wraps each op in payment and the refund ledger; the dev god-mode edit (`ApplyInstantly`) runs the whole spec at once for free. Never mutate the weapon from a host directly, or the instant path drifts from what a real job produces. A host that needs something at a precise point inside an op gets a callback (`onConverted` fires right after the replacement Thing spawns, `onTraitRemoved` between a removal and the conversion it may trigger, `onBondWiped` once a bond memory wipe has actually severed a bond), and that ordering is what keeps the driver's weapon pointer, refund credit and return mode right when a later step of the same op throws.

**Dev god-mode edit:** with `DebugSettings.ShowDevGizmos` (dev mode and god mode) a second, iconless `DEV:` gizmo appears after the real Customize gizmo on a ground weapon, the vanilla idiom: it is added, never swapped in for the real gizmo. It skips every gate and the targeter (only the spawned and multi-select checks still apply, so it also shows where the real gizmo is hidden), opens the dialog pawnless, and Confirm applies on the spot. The mode is fixed when the dialog is constructed, never re-read. In that mode the dialog has no pawn, so costs are zeroed where they enter it (`ChangeCost`, `ChangeRefund` and `MemoryWipeCost` return empty lists), which is also what keeps the pawn-dependent resource count unreachable: do not add a cost source that bypasses those three. The discovered-traits filter is off and def conversion is always allowed, and the trait rules, the memory-op gates and the bond-severed confirmation still apply. A customization job already running on the weapon is cancelled by the edit (retargeted on each conversion, told of a bond wipe so it does not re-equip and re-bond, then interrupted, so its normal weapon-return still finds a live Thing). Dev mode without god mode is untouched and still shows the diagnostic disabled reasons; the real gizmo and the right-click options stay on the real job flow even in god mode, which is how the real flow is tested with god mode on. Its strings are hardcoded English like vanilla's `DEV:` gizmos, so it adds no translation surface.

**Namespace Convention:** Use `*Patches` suffix for patch namespaces to avoid RimWorld type conflicts.

**Serialized Fields:** Use camelCase for fields serialized via `Scribe_Values.Look` to match save file XML element names (per .editorconfig). PascalCase for all other public members.

**Settings Triple Invariant (`PWU_Settings.cs`):** Every settings field must appear in three places with matching defaults: (1) field declaration, (2) `ResetToDefaults()`, (3) `ExposeData()`'s `Scribe_Values.Look` default. Missing a spot fails silently — drops from save, skips reset, or drifts from declared default. All three lists are kept in the UI's display order (the section ordering from `PWU_Mod.DoSettingsWindowContents`) with section comments, so a diff across the three blocks lines up row-for-row. When adding/removing/renaming a setting, update all three and slot it into its UI section.

**Settings window rows (`Core/PWU_Mod.cs`)** follow the family rules in `~/dev/RimworldModTemplate/Source/<version>/Settings/CLAUDE.md`; read them before adding or gating a row. In this file that means: a row another mod or DLC gates is drawn locked through `CheckboxRow(forced: false)` (or a disabled radio), never hidden, with `PWU_RequiresSuffix` only while the requirement is unmet; mod and DLC names reach the Keyed strings as coloured arguments (the colour constants at the top of the class, the maintainer's pick per name); every checkbox and slider tooltip ends "Default: {N}." and takes the default as its last argument, read from the `Defaults` instance (a fresh `PWU_Settings`), never a literal; and every vertical gap is one of the four named constants, placed between rows, with sections wrapped in `BeginSection`/`EndSection`. A tooltip carrying a coloured argument needs `.Resolve()`, because the implicit `TaggedString` to `string` conversion strips the tags.

**Player-facing text follows `l10n/languages/English.md`** (values in `1.6/Languages/**`, every language, not just English; `<label>`/`<description>`/`<jobString>` in `1.6/Defs/**`; `About.xml`; `.steamworkshop/`): read it before writing or changing any. Its mechanical rules (no dashes, semicolons, "Whether" openers or parenthetical asides) are checked by `Scripts/check-translations.py` as `[player text]` warnings, which `--strict` turns into release errors. Code comments, `<!-- EN: -->` mirrors, `Log.*` strings and this file are exempt.

**Shared l10n toolkit (`l10n/` submodule):** the family-wide translation process, per-language mechanics references, cross-language lessons, Workshop conventions, and the checker/refresh script engines live in the `rimworld-l10n` repo, consumed here as the `l10n/` git submodule (canonical working checkout: `~/dev/rimworld-l10n`). `Scripts/check-translations.py` and `Scripts/refresh-translation-expectations.py` are thin per-repo config shims over its engines. If `l10n/` is empty, run `git submodule update --init`. Never edit `l10n/` in place here: mod-independent learnings go upstream in the canonical checkout; mod-specific learnings go in this repo's `translate` skill/glossary. Upstream ships as semver release tags (`vMAJOR.MINOR.PATCH`; a major means this repo's shim or flow needs an edit), and the pin here moves only at release (release skill step 2), at the start of a translation pass, or when a new major lands, never per upstream commit, so `git submodule status` names the pinned tag and a stable repo's log stays free of pin bumps.

**Editing an English string breaks every translation:** `Scripts/check-translations.py` hard-errors STALE when a language's `<!-- EN: -->` comment no longer matches the English source verbatim. Change an English value and you must update that key's EN comment in all 9 language folders in the same commit. Run the script before committing.

**Workshop title coupling:** each language's `PWU_SettingsCategory` Keyed value is the localized Steam Workshop title and must equal the title line (line 1) of `.steamworkshop/Description/<Language>.txt` — always change the two together (English keeps `Persona Weapons Unbound` in both). German is the exception: it ships in game only, with no Workshop page and no `German.txt` (never create one; `l10n/workshop.md`), so its Keyed value has no title line to match.

**The DefInjected expected set is a probe dump, not the def XML:** `Scripts/expected-injections.json` is a checked-in dump of every injection point the *live* game sees for this mod — including vanilla-inherited fields and C#-default comp strings that never appear in this repo's XML (this mod's defs are self-contained today, but that is reproved each regen, not assumed) — produced by `Scripts/refresh-translation-expectations.py` driving the L10nProbe dev mod (source lives at `l10n/probe/`; build/deploy it only from the canonical `~/dev/rimworld-l10n` checkout — a submodule copy refuses to deploy by design) through the game's own walker, at the first post-load slot (after the game has injected translations, before any mod's static constructor, so a string another mod assigns to our defs at startup never becomes an expectation). Every dump records the boot's mod list and the refresh refuses one from any boot but this repo's pinned list: the integration smoke test boots VEF and VPWE and leaves such a dump in the probe's Output folder, so `--no-launch` right after a smoke run is refused by design, rerun without it. The checker refuses to run against stale expectations (any defName in `1.6/Defs/` the sidecar has never seen, or label/description text that drifted), so new content forces a regen and the regen sees everything the game sees; the `/release` skill regenerates every release, which also covers vanilla updates changing inherited text under unchanged defNames.

**No XML-doc comments:** We don't use `///` XML-doc style comments (`<summary>`, `<param>`, etc.) anywhere in this codebase — no tooling here consumes them. Use plain `//` comments instead.

**Label casing (vanilla convention):** thing/trait/def labels placed mid-sentence in player-facing text use the lowercase form (`LabelShort`, `.label`) — vanilla renders "Pick up monosword x1", never "Pick up Monosword x1"; named persona weapons keep their proper-noun capitalization either way since `LabelShort` doesn't lowercase, it just stops force-capitalizing. Keyed strings carry their own sentence-start capital; where a `{0}` placeholder can begin the sentence (bail messages, some translations reorder it there), `CapitalizeFirst()` the composed string instead of capitalizing the argument. `LabelCap`/`LabelShortCap` is for standalone display (list rows, name fields) and proper nouns (pawns, precepts).

**Per-load startup (`Core/PWU_Startup.cs`):** an in-process play-data reload (a main-menu language switch without restarting the game) replaces every def instance, and a `[StaticConstructorOnStartup]` type initializer never re-runs, so all def-derived caches, def injections and def-mutating settings (weapon registry, customize gizmo comp, bench set, recipe index, techprint count, persona-core recipe values) live in `PWU_Startup.Run()`, fired once per load (directly from `ModInitializer` on the first load, from the `StaticConstructorOnStartupUtility.CallAll` postfix on every reload), and everything it calls must stay idempotent. Mod-shipped textures die on the same reload (`ModContentPack.ClearDestroy` destroys every texture loaded from a mod's `Textures/` folder; vanilla and DLC textures come from Unity's built-in resources and persist), so a `[StaticConstructorOnStartup]` class keeps the attribute for the main-thread first load but exposes mod-shipped textures through a getter that re-resolves on a Unity-null `== null` check (`Defs/PWU_Textures.cs`), and per-load memo caches of such textures are cleared in `Run()`. Full rationale and the verified load ordering live in `Patches/StaticConstructorOnStartupUtility_CallAll_Patch.cs`.

**No `?.`/`??`/`??=` on Unity objects:** Never use null propagation or null coalescing on receivers deriving from `UnityEngine.Object` (`Material`, `Texture`, `RenderTexture`, `GameObject`, ...). Unity overloads `==` so destroyed objects compare equal to null; `?.` bypasses the overload with a raw reference check and then throws `MissingReferenceException` on the member access. Use explicit `== null`/`!= null` guards for those types. Verse types (`Thing`, `Pawn`, `ThingComp`, defs) are plain classes where `?.` is fine. Enforced at build time by UNT0007/UNT0008/UNT0023 (Microsoft.Unity.Analyzers). Corollary: never bulk-apply Roslynator's RCS1146 (use conditional access) fixer to Unity-typed receivers; see the note in `.editorconfig`.

**Warnings are build errors:** Both csproj files (mod and tests) set `TreatWarningsAsErrors`, so every compiler and analyzer warning fails the build. Severities are pinned in `.editorconfig`: `warning` blocks the build, `suggestion` is IDE-only. Fix the code, not the severity, unless the rule is wrong here.

## Debugging

1. **Enable RimWorld Dev Mode:** Settings → Dev Mode → Logging
2. **Log:** under `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\`
   (WSL: `/mnt/c/Users/*/AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/`; Linux:
   `~/.config/unity3d/Ludeon Studios/RimWorld by Ludeon Studios/`). On 1.7 it is `Logs/Player.log`,
   with a timestamp and level (`ERROR`, `WARN`, `INFO`) on every entry and `    at ...` stack frames
   under it; on 1.6 it is `Player.log` one level up. A 1.7 install leaves the 1.6 file in place,
   stale.
3. **Logging:** Use `Log.Message("[Persona Weapons Unbound] ...")` for mod-specific logs
4. **Inspect RimWorld API:** `monodis "$RIMWORLD_PATH/Assembly-CSharp.dll"` (or `ilspycmd ... -t
   "Namespace.ClassName"` for method bodies) on 1.7, where the assembly sits flat in the install
   root with `UnityStubs.dll` beside it for Unity-facing signatures; on 1.6 it is under
   `RimWorldWin64_Data/Managed/`. The local install's assembly is now the 1.7 one, so a
   decompile-verified call path in a def or code header that was verified on 1.6 should say so if
   it is re-verified on 1.7 and differs. The `rimworld-logs` skill covers both.
