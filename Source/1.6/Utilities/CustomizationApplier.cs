using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PersonaWeaponsUnbound
{
    // The weapon-mutation half of a customization: what each op of a
    // CustomizationSpec does to the weapon Thing, with nothing about who is
    // doing it or what it costs. Two hosts drive it:
    //
    //   JobDriver_CustomizeWeapon - one op per work cycle, paying each op's
    //     cost and crediting its refund around the call.
    //   ApplyInstantly (below)    - the dev god-mode edit: every op at once,
    //     free, no pawn.
    //
    // Both go through ApplyOp, so the instant path cannot drift from what a
    // real job produces. Anything a host needs at a precise point inside an
    // op arrives as a callback rather than a second copy of the sequencing.
    public static class CustomizationApplier
    {
        // Applies one op to the weapon and returns the live weapon Thing,
        // which is a different instance when the op crossed the 0<->1 trait
        // boundary and converted the def (base<->persona).
        //
        // vpweTexPaths is the spec's VPWE/VEF skin: the payload of a Restyle
        // op, and what every conversion stamps on the replacement Thing so it
        // does not roll a fresh random skin.
        //
        // onConverted fires right after the replacement weapon spawns and
        // before anything else touches it, so a host that tracks the weapon
        // (job target, reservations, selection) is already pointing at the
        // live Thing if a later step of the same op throws. onTraitRemoved
        // fires between a trait removal and the conversion it may trigger,
        // which is where the job credits the refund: a removal that then
        // fails to convert has still earned it. onBondWiped fires once a bond
        // memory wipe has actually severed a bond (not when the weapon turned
        // out to be unbonded), which is the job's cue to stop the pawn from
        // re-equipping the weapon and bonding it straight back.
        public static Thing ApplyOp(
            Thing weapon, CustomizationOp op, List<string> vpweTexPaths,
            bool allowDefConversion, Action<Thing> onConverted,
            Action onTraitRemoved = null, Action onBondWiped = null)
        {
            switch (op.type)
            {
                case OpType.RemoveTrait:
                    WeaponModificationUtility.RemoveTrait(weapon, op.trait);
                    onTraitRemoved?.Invoke();

                    // If removing the last trait, convert persona→base atomically
                    CompBladelinkWeapon removeComp = weapon.TryGetComp<CompBladelinkWeapon>();
                    if (removeComp?.TraitsListForReading.Count == 0 && allowDefConversion)
                    {
                        ThingDef baseDef = WeaponRegistry.GetBaseVariant(weapon.def);
                        if (baseDef != null)
                            weapon = ConvertInPlace(weapon, baseDef, vpweTexPaths, onConverted);
                    }
                    break;

                case OpType.Rename:
                    ApplyName(weapon, op);
                    break;

                case OpType.AddTrait:
                    // If weapon is currently base, convert base→persona first.
                    // AddTrait then bonds naturally on next equip (biocodeOnEquip);
                    // the fresh persona weapon must not be pre-bonded (spec §4).
                    if (!WeaponRegistry.IsPersonaWeapon(weapon.def) && allowDefConversion)
                    {
                        ThingDef personaDef = WeaponRegistry.GetPersonaVariant(weapon.def);
                        if (personaDef != null)
                            weapon = ConvertInPlace(weapon, personaDef, vpweTexPaths, onConverted);
                    }

                    WeaponModificationUtility.AddTrait(weapon, op.trait);

                    // Apply a bundled rename (merged from a Rename op that would
                    // have been a no-op when the weapon was in base state)
                    ApplyName(weapon, op);
                    break;

                case OpType.WipeMemory:
                    WipeMemory(weapon, op.memoryOp, onBondWiped);
                    break;

                case OpType.Restyle:
                    // Marker op: the payload rides the spec's vpweTexPaths, not
                    // this op (see OpType.Restyle). Null-safe/no-op on a weapon
                    // with no VPWE/VEF comp (base weapon, or VPWE/VEF absent) or
                    // when nothing was staged. ApplyTexPaths also dirties the map
                    // mesh itself when the weapon is spawned, so a live re-texture
                    // renders immediately without any extra plumbing here.
                    VPWEIntegration.ApplyTexPaths(weapon, vpweTexPaths);
                    break;
            }

            return weapon;
        }

        // A name rides on a Rename op, or on the first AddTrait op when the
        // weapon had to become a persona weapon first. It needs the persona
        // comps, so a weapon still in base state takes none.
        private static void ApplyName(Thing weapon, CustomizationOp op)
        {
            if (weapon.TryGetComp<CompBladelinkWeapon>() == null)
                return;
            if (op.nameToApply != null)
                WeaponModificationUtility.SetName(weapon, op.nameToApply);
        }

        private static void WipeMemory(Thing weapon, MemoryOpKind kind, Action onBondWiped)
        {
            CompBladelinkWeapon memoryComp = weapon.TryGetComp<CompBladelinkWeapon>();

            // defensive; op is only built for persona final states
            if (memoryComp == null)
                return;

            switch (kind)
            {
                case MemoryOpKind.WipeBonding:
                    if (memoryComp.Biocoded)
                    {
                        // severs bond, fires Notify_Unbonded per trait, strips bonded hediffs,
                        // resets lastKillTick (kill memory goes with the bond); biocodeOnEquip
                        // then re-arms bond-on-next-equip
                        memoryComp.UnCode();
                        onBondWiped?.Invoke();
                    }
                    break;
                case MemoryOpKind.WipeKillTracker:
                    // D18: "cleared" means a fresh kill clock while still
                    // bonded (TicksAbs — same 20-day grace D9 grants when
                    // adding NeedKill; −1 would risk an instant kill-thirst
                    // mood hit), or vanilla's −1 init state when unbonded
                    // (a freewielder that has killed).
                    WeaponModificationUtility.LastKillTickField?.SetValue(memoryComp,
                        memoryComp.Biocoded ? Find.TickManager.TicksAbs : -1);
                    break;
            }
        }

        // Converts a spawned weapon to a different ThingDef in place
        // (base<->persona): destroys it, spawns the replacement on the same
        // cell, tells the host, and returns the replacement.
        private static Thing ConvertInPlace(
            Thing weapon, ThingDef targetDef, List<string> vpweTexPaths, Action<Thing> onConverted)
        {
            // Downgrade (persona→base): sever the bond BEFORE the def swap while
            // the old weapon still exists, so UnCode clears the coded pawn's
            // bondedWeapon back-reference and biocode fields (spec §4). Biocode
            // state is never carried onto the new base weapon. On an upgrade the
            // old weapon has no CompBladelinkWeapon, so this is skipped.
            CompBladelinkWeapon oldBladelink = weapon.TryGetComp<CompBladelinkWeapon>();
            oldBladelink?.UnCode();

            Thing newWeapon = WeaponDefConversion.ConvertWeaponDef(weapon, targetDef);

            // Preserve the weapon's VPWE/VEF skin across the swap: a fresh persona
            // Thing would otherwise roll a new random skin on first render. Applied
            // before spawn so the first composition uses these paths. No-op on a
            // base target (no comp), when VPWE/VEF is absent, or when nothing was
            // captured (non-VPWE weapon). See VPWEIntegration.
            VPWEIntegration.ApplyTexPaths(newWeapon, vpweTexPaths);

            IntVec3 pos = weapon.Position;
            Map map = weapon.Map;

            // Transfer relic status and authored art BEFORE destroying the old
            // weapon: relic transfer keeps Thing.Destroy() from firing
            // Notify_ThingLost on the precept, and art transfer hands off the
            // TaleReference before PostDestroy would tear it down.
            WeaponDefConversion.TransferRelicStatus(weapon, newWeapon);
            WeaponDefConversion.TransferArt(weapon, newWeapon);

            if (!weapon.Destroyed)
                weapon.Destroy();

            GenSpawn.Spawn(newWeapon, pos, map);
            onConverted?.Invoke(newWeapon);
            return newWeapon;
        }

        // The dev god-mode edit: applies a whole spec to a spawned weapon on
        // the spot. No pawn, no workbench, no work, and nothing is paid or
        // refunded; the spec's cost fields are ignored. Def conversion is
        // always allowed, whatever the allowDefConversion setting says.
        // Returns the live weapon, a different Thing after a conversion.
        //
        // A conversion spawns a fresh Thing, so the old one's selection and
        // forbidden flag are carried over by hand (both sampled up front: a
        // spec can convert twice, persona→base then base→persona).
        //
        // A customization job already under way on this weapon is cancelled,
        // whatever phase it is in: its spec was built against the weapon as
        // it was, and applying those ops on top of this edit would add traits
        // twice or remove ones no longer there. The cancel runs after the
        // edit rather than before so the job's own interruption cleanup sees
        // the live weapon: each conversion retargets the job first, and the
        // interrupt then queues the usual walk-back-and-re-equip against a
        // Thing that still exists. A bond wipe is passed on to the job for
        // the same reason the job heeds its own: without it that re-equip
        // would bond the weapon straight back. The cancel is in a finally so
        // a throw part-way through the edit still cancels the job. The dialog
        // that calls this holds the game paused, so no tick runs in between.
        //
        // Throws whatever an op throws; the weapon is then part-edited and
        // the caller reports it.
        public static Thing ApplyInstantly(Thing weapon, CustomizationSpec spec)
        {
            bool wasSelected = Find.Selector.IsSelected(weapon);
            bool wasForbidden = weapon.TryGetComp<CompForbiddable>()?.Forbidden == true;
            List<JobDriver_CustomizeWeapon> jobs = JobDriver_CustomizeWeapon.ActiveOn(weapon);

            Thing live = weapon;
            try
            {
                foreach (CustomizationOp op in spec.operations)
                {
                    ApplyOp(live, op, spec.vpweTexPaths, allowDefConversion: true,
                        onConverted: converted =>
                        {
                            live = converted;
                            if (wasForbidden)
                                converted.SetForbidden(true, warnOnFail: false);
                            if (wasSelected)
                                Find.Selector.Select(converted,
                                    playSound: false, forceDesignatorDeselect: false);
                            foreach (JobDriver_CustomizeWeapon driver in jobs)
                                driver.RetargetWeapon(converted);
                        },
                        onBondWiped: () =>
                        {
                            foreach (JobDriver_CustomizeWeapon driver in jobs)
                                driver.NotifyBondWiped();
                        });
                }
            }
            finally
            {
                // Contained per job: a throw here would otherwise replace
                // the op exception already on its way to the caller.
                foreach (JobDriver_CustomizeWeapon driver in jobs)
                {
                    try
                    {
                        driver.InterruptForInstantEdit();
                    }
                    catch (Exception ex)
                    {
                        Log.Error("[Persona Weapons Unbound] Could not cancel the customization "
                            + "job running on a god-mode edited weapon: " + ex);
                    }
                }
            }

            return live;
        }
    }
}
