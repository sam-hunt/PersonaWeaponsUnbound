using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace PersonaWeaponsUnbound
{
    // Snapshot of which weapon traits exist on player-discoverable persona weapons,
    // classified by whether any source weapon is held by a non-hostile actor.
    //
    // Sources counted:
    //   - Ground weapons on any loaded map, on tiles not currently fogged.
    //   - Weapons equipped/inventoried/carried by spawned pawns on those maps.
    //   - Weapons equipped/inventoried/carried by pawns in player-faction caravans.
    //   - Weapons held inside player-owned containers on those maps (outfit
    //     stands, transporters, modded storage that keeps its contents
    //     despawned). Vanilla shelves need no such rule: Building_Storage keeps
    //     its items spawned, so the ground scan already sees them.
    // Weapons inside any other non-spawned ThingHolder (unopened caskets and
    // crates, another faction's containers) stay excluded: they don't appear
    // in ListerThings and their holder fails the player-owned test.
    //
    // Built once at dialog construction; treat as immutable thereafter.
    public sealed class TraitProgressionPool
    {
        // Per-trait counts. nonHostile = sources NOT held by a hostile pawn
        // (ground items, friendly/neutral pawns, dead pawns, player caravans).
        private readonly Dictionary<WeaponTraitDef, int> nonHostileCount;
        private readonly Dictionary<WeaponTraitDef, int> hostileCount;

        private TraitProgressionPool(
            Dictionary<WeaponTraitDef, int> nonHostile,
            Dictionary<WeaponTraitDef, int> hostile)
        {
            nonHostileCount = nonHostile;
            hostileCount = hostile;
        }

        // True if at least one player-discoverable weapon (anywhere) carries this trait.
        // Traits failing this should be hidden entirely from the customization dialog.
        public bool IsVisible(WeaponTraitDef trait)
            => nonHostileCount.ContainsKey(trait) || hostileCount.ContainsKey(trait);

        // True if at least one source for this trait is NOT held by a hostile pawn.
        // Traits visible but failing this should appear in the dialog as disabled
        // with a "only on hostile" rejection reason.
        public bool HasNonHostileSource(WeaponTraitDef trait)
            => nonHostileCount.TryGetValue(trait, out int n) && n > 0;

        // True when removing the given weapon's contribution would leave no other
        // non-hostile source for this trait. Used to flag "last copy" traits in
        // the LHS chip list with a yellow warning.
        public bool IsLastNonHostileSource(WeaponTraitDef trait, IList<WeaponTraitDef> weaponTraits)
        {
            if (!nonHostileCount.TryGetValue(trait, out int total))
                return false;
            int contribution = (weaponTraits?.Contains(trait) == true) ? 1 : 0;
            return total - contribution <= 0;
        }

        // Builds the pool by scanning all loaded maps and player-faction caravans.
        // Errors during scan are logged and the partially-built pool is returned.
        public static TraitProgressionPool Build()
        {
            var nonHostile = new Dictionary<WeaponTraitDef, int>();
            var hostile = new Dictionary<WeaponTraitDef, int>();

            List<Map> maps = Find.Maps;
            if (maps != null)
            {
                foreach (Map map in maps)
                {
                    try { ScanMap(map, nonHostile, hostile); }
                    catch (Exception ex)
                    {
                        Log.Error("[Persona Weapons Unbound] Progression scan failed for map "
                            + map + ": " + ex);
                    }
                }
            }

            WorldObjectsHolder worldObjects = Find.WorldObjects;
            if (worldObjects != null)
            {
                foreach (Caravan caravan in worldObjects.Caravans)
                {
                    if (!caravan.IsPlayerControlled)
                        continue;
                    foreach (Pawn p in caravan.PawnsListForReading)
                    {
                        try { ScanPawn(p, isHostile: false, nonHostile, hostile); }
                        catch (Exception ex)
                        {
                            Log.Error("[Persona Weapons Unbound] Progression scan failed for caravan pawn "
                                + p + ": " + ex);
                        }
                    }
                }
            }

            return new TraitProgressionPool(nonHostile, hostile);
        }

        private static void ScanMap(
            Map map,
            Dictionary<WeaponTraitDef, int> nonHostile,
            Dictionary<WeaponTraitDef, int> hostile)
        {
            if (map?.listerThings == null)
                return;

            FogGrid fog = map.fogGrid;

            // Ground/loose persona weapons. ListerThings excludes things held in
            // non-spawned ThingOwners (pawn equipment/inventory, casket contents);
            // ScanPlayerHolders below adds back the holders that count.
            foreach (Thing t in map.listerThings.AllThings)
            {
                if (t is Pawn)
                    continue;
                if (!WeaponRegistry.IsPersonaWeapon(t.def))
                    continue;
                IntVec3 pos = t.PositionHeld;
                if (fog?.IsFogged(pos) == true)
                    continue;
                AddWeaponTraits(t, nonHostile);
            }

            ScanPlayerHolders(map, fog, nonHostile, hostile);

            // Pawn-held weapons. A pawn standing in a fogged cell shouldn't reveal
            // its weapon, so the fog check applies symmetrically here.
            if (map.mapPawns != null)
            {
                foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
                {
                    if (fog?.IsFogged(p.Position) == true)
                        continue;
                    bool isHostile = p.HostileTo(Faction.OfPlayer);
                    ScanPawn(p, isHostile, nonHostile, hostile);
                }
            }
        }

        // Reused across scans; the dialog is built on the main thread only.
        private static readonly List<Thing> tmpHolderRoot = new List<Thing>(1);
        private static readonly List<IThingHolder> tmpHolders = new List<IThingHolder>();
        private static readonly List<Thing> tmpHeldThings = new List<Thing>();
        private static readonly HashSet<Thing> tmpCountedHeld = new HashSet<Thing>();

        // Weapons held inside player-owned holders. Ownership is the
        // whole "not sealed away" test: an unopened casket or crate is never
        // player-owned (Building_Casket refuses a claim while its contents are
        // unknown; decompile-verified on 1.6 and 1.7), and neither is another
        // faction's container, so no per-type opened check is needed and a
        // modded loot container fails it by default.
        private static void ScanPlayerHolders(
            Map map, FogGrid fog,
            Dictionary<WeaponTraitDef, int> nonHostile,
            Dictionary<WeaponTraitDef, int> hostile)
        {
            Faction player = Faction.OfPlayer;
            tmpCountedHeld.Clear();
            try
            {
                List<Thing> candidates = map.listerThings.ThingsInGroup(ThingRequestGroup.ThingHolder);
                for (int i = 0; i < candidates.Count; i++)
                {
                    Thing root = candidates[i];
                    // Spawned pawns are scanned separately, with their own
                    // hostility split.
                    if (root is Pawn || root.Faction != player)
                        continue;
                    if (fog?.IsFogged(root.Position) == true)
                        continue;

                    // The thing itself and any holder comps, as Map.GetChildHolders
                    // collects them.
                    tmpHolderRoot.Clear();
                    tmpHolderRoot.Add(root);
                    tmpHolders.Clear();
                    ThingOwnerUtility.AppendThingHoldersFromThings(tmpHolders, tmpHolderRoot);

                    for (int h = 0; h < tmpHolders.Count; h++)
                    {
                        ThingOwnerUtility.GetAllThingsRecursively(tmpHolders[h], tmpHeldThings);
                        for (int j = 0; j < tmpHeldThings.Count; j++)
                            CountHeldThing(tmpHeldThings[j], player, nonHostile, hostile);
                    }
                }
            }
            finally
            {
                tmpHolderRoot.Clear();
                tmpHolders.Clear();
                tmpHeldThings.Clear();
                tmpCountedHeld.Clear();
            }
        }

        private static void CountHeldThing(
            Thing held, Faction player,
            Dictionary<WeaponTraitDef, int> nonHostile,
            Dictionary<WeaponTraitDef, int> hostile)
        {
            // A spawned thing was already counted by the ground scan (a holder
            // may report things it keeps on the map), and a thing reachable
            // through both a building and its comp must count once, or the
            // last-copy warning would miss it.
            if (held.Spawned || !tmpCountedHeld.Add(held))
                return;

            if (!WeaponRegistry.IsPersonaWeapon(held.def))
                return;

            // A held pawn (cryptosleep casket, shuttle) keeps the hostility
            // split the spawned-pawn scan applies. A corpse's pawn counts as
            // non-hostile, like any other dead pawn's gear.
            Pawn holder = ThingOwnerUtility.GetAnyParent<Pawn>(held);
            bool isHostile = holder != null && !holder.Dead && holder.HostileTo(player);
            AddWeaponTraits(held, isHostile ? hostile : nonHostile);
        }

        private static void ScanPawn(
            Pawn p, bool isHostile,
            Dictionary<WeaponTraitDef, int> nonHostile,
            Dictionary<WeaponTraitDef, int> hostile)
        {
            Dictionary<WeaponTraitDef, int> bucket = isHostile ? hostile : nonHostile;

            ThingWithComps eq = p.equipment?.Primary;
            if (eq != null && WeaponRegistry.IsPersonaWeapon(eq.def))
                AddWeaponTraits(eq, bucket);

            if (p.inventory?.innerContainer != null)
            {
                foreach (Thing item in p.inventory.innerContainer)
                {
                    if (WeaponRegistry.IsPersonaWeapon(item.def))
                        AddWeaponTraits(item, bucket);
                }
            }

            Thing carried = p.carryTracker?.CarriedThing;
            if (carried != null && WeaponRegistry.IsPersonaWeapon(carried.def))
                AddWeaponTraits(carried, bucket);
        }

        private static void AddWeaponTraits(Thing weapon, Dictionary<WeaponTraitDef, int> dest)
        {
            CompBladelinkWeapon comp = weapon.TryGetComp<CompBladelinkWeapon>();
            List<WeaponTraitDef> traits = comp?.TraitsListForReading;
            if (traits == null)
                return;
            for (int i = 0; i < traits.Count; i++)
                AddTrait(traits[i], dest);
        }

        private static void AddTrait(WeaponTraitDef trait, Dictionary<WeaponTraitDef, int> dest)
        {
            if (trait == null)
                return;
            if (dest.TryGetValue(trait, out int n))
                dest[trait] = n + 1;
            else
                dest[trait] = 1;
        }
    }
}
