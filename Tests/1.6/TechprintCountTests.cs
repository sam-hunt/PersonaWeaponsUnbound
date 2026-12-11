using System.Collections.Generic;
using System.Runtime.Serialization;
using RimWorld;
using Verse;
using Xunit;

namespace PersonaWeaponsUnbound.Tests
{
    // The techprint count setting must never leave the research project
    // requiring a techprint the game has no item for: that state makes
    // TechprintUtility throw while any trader generates techprint stock, and
    // the trader arrives with nothing (reported from a modpack where another
    // mod had zeroed techprint counts before the item was generated).
    public class TechprintCountTests
    {
        // Uninitialized for the same reason as TestHelpers.MakeDef: def
        // constructors reach into Unity.
        private static ResearchProjectDef MakeProject(string defName, int techprintCount)
        {
            var project = (ResearchProjectDef)FormatterServices.GetUninitializedObject(typeof(ResearchProjectDef));
            project.defName = defName;
            project.techprintCount = techprintCount;
            return project;
        }

        private static ThingDef MakeTechprintItem(ResearchProjectDef project)
        {
            ThingDef def = TestHelpers.MakeDef("Techprint_" + project.defName);
            def.comps = new List<CompProperties>
            {
                new CompProperties_Forbiddable(),
                new CompProperties_Techprint { project = project },
            };
            return def;
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void ItemExists_AppliesConfiguredCount(int configured)
        {
            ResearchProjectDef project = MakeProject("Project", 1);
            var thingDefs = new List<ThingDef> { TestHelpers.MakeDef("Steel"), MakeTechprintItem(project) };

            Assert.True(PWU_ResearchDefOf.ApplyTechprintCount(project, thingDefs, configured));
            Assert.Equal(configured, project.techprintCount);
        }

        // The reported case: another mod patched the count to 0, so the game
        // generated no item, and the default setting of 1 must not write the
        // requirement back.
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void ItemMissing_HoldsCountAtZero(int configured)
        {
            ResearchProjectDef project = MakeProject("Project", 0);
            var thingDefs = new List<ThingDef> { TestHelpers.MakeDef("Steel") };

            Assert.False(PWU_ResearchDefOf.ApplyTechprintCount(project, thingDefs, configured));
            Assert.Equal(0, project.techprintCount);
        }

        // The item was generated and then removed by another mod: the XML
        // count of 1 is itself the hazard, and is cleared.
        [Fact]
        public void ItemMissing_ClearsCountTheXmlShipped()
        {
            ResearchProjectDef project = MakeProject("Project", 1);

            Assert.False(PWU_ResearchDefOf.ApplyTechprintCount(project, new List<ThingDef>(), 1));
            Assert.Equal(0, project.techprintCount);
        }

        [Fact]
        public void AnotherProjectsItem_DoesNotCount()
        {
            ResearchProjectDef project = MakeProject("Project", 0);
            ResearchProjectDef other = MakeProject("Other", 1);
            var thingDefs = new List<ThingDef> { MakeTechprintItem(other) };

            Assert.False(PWU_ResearchDefOf.HasTechprintItem(project, thingDefs));
            Assert.True(PWU_ResearchDefOf.HasTechprintItem(other, thingDefs));
        }
    }
}
