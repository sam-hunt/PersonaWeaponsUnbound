using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PersonaWeaponsUnbound
{
    [DefOf]
    public static class PWU_ResearchDefOf
    {
        public static ResearchProjectDef PWU_BladelinkCustomization;

        // Vanilla ("machine persuasion"); gates the optional persona-core
        // recipe, and its label is quoted in that setting's tooltip.
        public static ResearchProjectDef ShipComputerCore;

        // Whether the game generated the project's techprint item this load.
        // False locks the settings slider at 0 (PWU_Mod). Refreshed by every
        // ApplyTechprintCount, so it follows an in-process reload.
        public static bool TechprintAvailable { get; private set; }

        // Applies the configured techprint count (PWU_Settings.techprintCount)
        // to the live research def. RimWorld.ResearchProjectDef.TechprintRequirementMet
        // reads the field directly, so this takes effect immediately with no restart (fork
        // spec §7, D4). Called once per load (PWU_Startup.Run) and again every
        // time settings are written (PWU_Mod.WriteSettings).
        //
        // The count is only ever raised above 0 while the techprint item
        // exists. ThingDefGenerator_Techprints creates that item during def
        // generation, from the count the XML holds after patches, long before
        // this runs. A mod that zeroes techprint counts (or removes the item)
        // leaves the project without one, and writing a count above 0 back
        // onto it makes ResearchProjectDef.Techprint return null, which
        // TechprintUtility.GetResearchProjectsNeedingTechprintsNow dereferences
        // for every project with TechprintCount > 0. The throw is caught by
        // ThingSetMaker.Generate, which destroys the whole stock, so every
        // trader carrying a StockGenerator_Techprints arrives empty. Verified
        // by decompile on 1.6 and 1.7.
        public static void ApplyTechprintCount()
        {
            // Null if another mod removed the project; DefOf binding already
            // logged that, and there is nothing to apply the count to.
            if (PWU_BladelinkCustomization == null)
            {
                TechprintAvailable = false;
                return;
            }

            TechprintAvailable = ApplyTechprintCount(
                PWU_BladelinkCustomization,
                DefDatabase<ThingDef>.AllDefsListForReading,
                PWU_Mod.Settings.techprintCount);
        }

        // The def-database-free core, split out for the headless tests.
        // Returns whether the project has a techprint item.
        internal static bool ApplyTechprintCount(
            ResearchProjectDef project, List<ThingDef> thingDefs, int configuredCount)
        {
            bool available = HasTechprintItem(project, thingDefs);
            project.techprintCount = available ? configuredCount : 0;
            return available;
        }

        // Same match ResearchProjectDef.Techprint makes (a ThingDef whose
        // CompProperties_Techprint points at the project), without going
        // through that getter: it returns null whenever the count is 0 and
        // logs an error when it finds nothing.
        internal static bool HasTechprintItem(ResearchProjectDef project, List<ThingDef> thingDefs)
        {
            for (int i = 0; i < thingDefs.Count; i++)
            {
                List<CompProperties> comps = thingDefs[i].comps;
                if (comps == null)
                    continue;
                for (int j = 0; j < comps.Count; j++)
                {
                    if (comps[j] is CompProperties_Techprint techprint && techprint.project == project)
                        return true;
                }
            }
            return false;
        }
    }
}
