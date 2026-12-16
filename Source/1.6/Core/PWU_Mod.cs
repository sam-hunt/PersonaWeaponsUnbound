using System;
using PersonaWeaponsUnbound.HaulPlanning;
using RimWorld;
using UnityEngine;
using Verse;

namespace PersonaWeaponsUnbound
{
    public class PWU_Mod : Mod
    {
        // Setter is internal so the headless test suite can install a settings instance.
        public static PWU_Settings Settings { get; internal set; }

        private Vector2 settingsScroll;
        private float settingsHeight;

        // Whether the skill-check subsection is expanded. Purely a dialog-level
        // view state (never scribed): derived from the stored subject the first
        // time the dialog draws after opening, then driven only by the
        // player's own clicks on the "Require minimum skill" checkbox. Null
        // means "derive on next draw"; WriteSettings (fired when the dialog
        // closes) and Reset to defaults clear it so the next open re-derives.
        private static bool? skillCheckExpanded;

        // The declared defaults, read off a fresh instance so the tooltips'
        // "Default: {N}." and the sliders' "(default)" suffix cannot drift
        // from the field initializers in PWU_Settings.
        private static readonly PWU_Settings Defaults = new PWU_Settings();

        // The colours the optional DLC's and mods' names take wherever this
        // window prints them, the maintainer's pick per name (the family
        // settings rules: RimworldModTemplate,
        // Source/<version>/Settings/CLAUDE.md, "Mod and DLC colours").
        // Ideology's is a readable red-orange, since its ExpansionDef badge
        // fill (179, 125, 125) is too muted for text; Vanilla Skills Expanded
        // takes the yellow of its preview art, Vanilla Expanded Framework the
        // orange of the hazard stripes on its own, and Vanilla Persona Weapons
        // Expanded the teal of its backdrop, since its title's yellow and gold
        // are taken by Vanilla Skills Expanded and Royalty.
        private static readonly Color IdeologyColor = ColorLibrary.Salmon;
        private static readonly Color VseColor = ColorLibrary.Yellow;
        private static readonly Color VefColor = ColorLibrary.Orange;
        private static readonly Color VpweColor = ColorLibrary.Turquoise;

        public PWU_Mod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<PWU_Settings>();
        }

        public override string SettingsCategory() => "PWU_SettingsCategory".Translate();

        public override void WriteSettings()
        {
            base.WriteSettings();
            // Live-apply: the techprint slider takes effect immediately, no restart
            // required (fork spec §7, D4). Same for the persona-core recipe's
            // ingredient count and skill requirement.
            PWU_ResearchDefOf.ApplyTechprintCount();
            PWU_RecipeDefOf.ApplyPersonaCoreRecipeSettings();
            // The persona-core recipe toggle itself is not live: it's an XML
            // patch gate (PatchOperation_UnlessPersonaCoreRecipeEnabled) that
            // only runs at load, so it takes effect on restart.
            skillCheckExpanded = null;
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            float buttonHeight = 30f;
            float buttonGap = 10f;
            Rect viewRect = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - buttonHeight - buttonGap);
            Rect buttonRect = new Rect(inRect.x, inRect.yMax - buttonHeight, 200f, buttonHeight);

            float innerWidth = viewRect.width - 16f;
            Rect innerRect = new Rect(0f, 0f, innerWidth, Mathf.Max(settingsHeight, viewRect.height));
            Widgets.BeginScrollView(viewRect, ref settingsScroll, innerRect);

            Listing_Standard listing = new Listing_Standard();
            listing.Begin(new Rect(0f, 0f, innerWidth - 8f, 99999f));
            GameFont prev = Text.Font;

            listing.Gap();

            BeginSection(listing, "PWU_SettingsProgression".Translate());

            listing.CheckboxLabeled(
                "PWU_RestrictTraitsToDiscovered".Translate(),
                ref Settings.restrictTraitsToDiscovered,
                "PWU_RestrictTraitsToDiscoveredDesc".Translate(
                    StateWord(Defaults.restrictTraitsToDiscovered)).Resolve());

            EndSection(listing);

            BeginSection(listing, "PWU_SettingsTraitCosts".Translate());

            listing.CheckboxLabeled(
                "PWU_FirstTraitCostsPersonaCore".Translate(),
                ref Settings.firstTraitCostsPersonaCore,
                "PWU_FirstTraitCostsPersonaCoreDesc".Translate(
                    StateWord(Defaults.firstTraitCostsPersonaCore)).Resolve());

            listing.Gap(RowGap);

            string baseCostLabel = "PWU_TraitChangeBaseComponentCost".Translate(Settings.traitChangeBaseComponentCost);
            if (Settings.traitChangeBaseComponentCost == Defaults.traitChangeBaseComponentCost)
                baseCostLabel += "PWU_DefaultSuffix".Translate();
            listing.Label(baseCostLabel, tooltip: "PWU_TraitChangeBaseComponentCostDesc".Translate(
                Defaults.traitChangeBaseComponentCost));
            Settings.traitChangeBaseComponentCost =
                Mathf.RoundToInt(SliderRow(listing, Settings.traitChangeBaseComponentCost, 0f, 10f));

            listing.Gap(RowGap);

            string surchargeThresholdLabel = "PWU_TraitChangeQualitySurchargeThreshold".Translate(
                Settings.traitChangeQualitySurchargeThreshold.GetLabel());
            if (Settings.traitChangeQualitySurchargeThreshold == Defaults.traitChangeQualitySurchargeThreshold)
                surchargeThresholdLabel += "PWU_DefaultSuffix".Translate();
            listing.Label(surchargeThresholdLabel, tooltip: "PWU_TraitChangeQualitySurchargeThresholdDesc".Translate(
                Defaults.traitChangeQualitySurchargeThreshold.GetLabel()));
            float surchargeThresholdValue = (int)Settings.traitChangeQualitySurchargeThreshold;
            surchargeThresholdValue = SliderRow(listing, surchargeThresholdValue, 0f, (int)QualityCategory.Legendary);
            Settings.traitChangeQualitySurchargeThreshold = (QualityCategory)Mathf.RoundToInt(surchargeThresholdValue);

            listing.Gap(RowGap);

            string surchargePerLevelLabel = "PWU_TraitChangeQualitySurchargePerLevel".Translate(
                Settings.traitChangeQualitySurchargePerLevel);
            if (Settings.traitChangeQualitySurchargePerLevel == Defaults.traitChangeQualitySurchargePerLevel)
                surchargePerLevelLabel += "PWU_DefaultSuffix".Translate();
            listing.Label(surchargePerLevelLabel, tooltip: "PWU_TraitChangeQualitySurchargePerLevelDesc".Translate(
                Defaults.traitChangeQualitySurchargePerLevel));
            Settings.traitChangeQualitySurchargePerLevel =
                Mathf.RoundToInt(SliderRow(listing, Settings.traitChangeQualitySurchargePerLevel, 0f, 5f));

            listing.Gap(RowGap);

            listing.Label("PWU_CostTableHeader".Translate());
            listing.Gap(OptionGap);
            DrawCostTable(listing);

            EndSection(listing);

            BeginSection(listing, "PWU_SettingsMemoryCosts".Translate());

            string wipeBondingLabel = "PWU_WipeBondingComponentCost".Translate(
                Settings.wipeBondingComponentCost);
            if (Settings.wipeBondingComponentCost == Defaults.wipeBondingComponentCost)
                wipeBondingLabel += "PWU_DefaultSuffix".Translate();
            listing.Label(wipeBondingLabel, tooltip: "PWU_WipeBondingComponentCostDesc".Translate(
                Defaults.wipeBondingComponentCost));
            Settings.wipeBondingComponentCost =
                Mathf.RoundToInt(SliderRow(listing, Settings.wipeBondingComponentCost, 0f, 5f));

            listing.Gap(RowGap);

            string wipeKillTrackerLabel = "PWU_WipeKillTrackerComponentCost".Translate(
                Settings.wipeKillTrackerComponentCost);
            if (Settings.wipeKillTrackerComponentCost == Defaults.wipeKillTrackerComponentCost)
                wipeKillTrackerLabel += "PWU_DefaultSuffix".Translate();
            listing.Label(wipeKillTrackerLabel, tooltip: "PWU_WipeKillTrackerComponentCostDesc".Translate(
                Defaults.wipeKillTrackerComponentCost));
            Settings.wipeKillTrackerComponentCost =
                Mathf.RoundToInt(SliderRow(listing, Settings.wipeKillTrackerComponentCost, 0f, 5f));

            EndSection(listing);

            BeginSection(listing, "PWU_SettingsPrerequisites".Translate());

            string qualityLabel = "PWU_MinimumQuality".Translate(Settings.minimumQuality.GetLabel());
            if (Settings.minimumQuality == Defaults.minimumQuality)
                qualityLabel += "PWU_DefaultSuffix".Translate();
            else if (Settings.minimumQuality == QualityCategory.Normal)
                qualityLabel += "PWU_RecommendedSuffix".Translate();
            listing.Label(qualityLabel, tooltip: "PWU_MinimumQualityDesc".Translate(
                Defaults.minimumQuality.GetLabel()));
            float qualityValue = (int)Settings.minimumQuality;
            qualityValue = SliderRow(listing, qualityValue, 0f, (int)QualityCategory.Legendary);
            Settings.minimumQuality = (QualityCategory)Mathf.RoundToInt(qualityValue);

            listing.Gap(RowGap);

            listing.CheckboxLabeled(
                "PWU_AllowDefConversion".Translate(),
                ref Settings.allowDefConversion,
                "PWU_AllowDefConversionDesc".Translate(StateWord(Defaults.allowDefConversion)).Resolve());

            listing.Gap(RowGap);

            listing.CheckboxLabeled(
                "PWU_RequireCustomizationResearch".Translate(),
                ref Settings.requireCustomizationResearch,
                "PWU_RequireCustomizationResearchDesc".Translate(
                    PWU_ResearchDefOf.PWU_BladelinkCustomization.label,
                    StateWord(Defaults.requireCustomizationResearch)).Resolve());

            listing.Gap(RowGap);

            if (PWU_ResearchDefOf.TechprintAvailable)
            {
                string techprintLabel = "PWU_TechprintCount".Translate(Settings.techprintCount);
                if (Settings.techprintCount == Defaults.techprintCount)
                    techprintLabel += "PWU_DefaultSuffix".Translate();
                listing.Label(techprintLabel, tooltip: "PWU_TechprintCountDesc".Translate(
                    PWU_ResearchDefOf.PWU_BladelinkCustomization.label,
                    Defaults.techprintCount));
                Settings.techprintCount = Mathf.RoundToInt(SliderRow(listing, Settings.techprintCount, 0f, 3f));
            }
            else
            {
                // The game has no techprint item for the project this load
                // (another mod removed it or zeroed techprint counts), so the
                // def is held at 0 (PWU_ResearchDefOf.ApplyTechprintCount) and
                // the row shows that forced 0, grey and inert. The stored
                // count is left alone and comes back once the item does. No
                // restart suffix: the item only returns with a mod list
                // change, which restarts the game anyway.
                DrawInertSlider(listing,
                    "PWU_TechprintCount".Translate(0) + "PWU_UnavailableSuffix".Translate(),
                    0f, 0f, 3f,
                    "PWU_TechprintCountUnavailableDesc".Translate(
                        PWU_ResearchDefOf.PWU_BladelinkCustomization.label));
            }

            listing.Gap(RowGap);

            DrawSkillCheckSettings(listing);

            EndSection(listing);

            BeginSection(listing, "PWU_SettingsCraftingRecipes".Translate());

            listing.CheckboxLabeled(
                "PWU_EnableMonoswordRecipe".Translate(),
                ref Settings.enableMonoswordRecipe,
                "PWU_EnableMonoswordRecipeDesc".Translate(
                    PWU_RecipeDefOf.PWU_Make_MonoSword.label,
                    PWU_ThingDefOf.FabricationBench.label,
                    PWU_ResearchDefOf.PWU_BladelinkCustomization.label,
                    StateWord(Defaults.enableMonoswordRecipe)).Resolve());

            listing.Gap(RowGap);

            listing.CheckboxLabeled(
                "PWU_EnablePlasmaswordRecipe".Translate(),
                ref Settings.enablePlasmaswordRecipe,
                "PWU_EnablePlasmaswordRecipeDesc".Translate(
                    PWU_RecipeDefOf.PWU_Make_PlasmaSword.label,
                    PWU_ThingDefOf.FabricationBench.label,
                    PWU_ResearchDefOf.PWU_BladelinkCustomization.label,
                    StateWord(Defaults.enablePlasmaswordRecipe)).Resolve());

            listing.Gap(RowGap);

            listing.CheckboxLabeled(
                "PWU_EnableZeushammerRecipe".Translate(),
                ref Settings.enableZeushammerRecipe,
                "PWU_EnableZeushammerRecipeDesc".Translate(
                    PWU_RecipeDefOf.PWU_Make_Zeushammer.label,
                    PWU_ThingDefOf.FabricationBench.label,
                    PWU_ResearchDefOf.PWU_BladelinkCustomization.label,
                    StateWord(Defaults.enableZeushammerRecipe)).Resolve());

            listing.Gap(RowGap);

            // The toggle is applied by an XML patch at load, so unlike every
            // other setting here it only takes effect on restart.
            listing.CheckboxLabeled(
                "PWU_EnablePersonaCoreRecipe".Translate() + "PWU_RestartRequiredSuffix".Translate(),
                ref Settings.enablePersonaCoreRecipe,
                "PWU_EnablePersonaCoreRecipeDesc".Translate(
                    PWU_RecipeDefOf.PWU_Make_AIPersonaCore.label,
                    PWU_ThingDefOf.FabricationBench.label,
                    PWU_ResearchDefOf.ShipComputerCore.label,
                    StateWord(Defaults.enablePersonaCoreRecipe)).Resolve());

            // The two sliders below only configure the recipe above, so they
            // stay hidden while it's off (the default) rather than sitting
            // there dead.
            if (Settings.enablePersonaCoreRecipe)
            {
                listing.Gap(RowGap);

                string coreComponentLabel = "PWU_PersonaCoreRecipeComponentCost".Translate(
                    Settings.personaCoreRecipeComponentCost);
                if (Settings.personaCoreRecipeComponentCost == Defaults.personaCoreRecipeComponentCost)
                    coreComponentLabel += "PWU_DefaultSuffix".Translate();
                listing.Label(coreComponentLabel, tooltip: "PWU_PersonaCoreRecipeComponentCostDesc".Translate(
                    Defaults.personaCoreRecipeComponentCost));
                Settings.personaCoreRecipeComponentCost =
                    Mathf.RoundToInt(SliderRow(listing, Settings.personaCoreRecipeComponentCost, 5f, 30f));

                listing.Gap(RowGap);

                string coreSkillLabel = "PWU_PersonaCoreRecipeMinSkill".Translate(
                    Settings.personaCoreRecipeMinSkill);
                if (Settings.personaCoreRecipeMinSkill == Defaults.personaCoreRecipeMinSkill)
                    coreSkillLabel += "PWU_DefaultSuffix".Translate();
                listing.Label(coreSkillLabel, tooltip: "PWU_PersonaCoreRecipeMinSkillDesc".Translate(
                    Defaults.personaCoreRecipeMinSkill));
                Settings.personaCoreRecipeMinSkill =
                    Mathf.RoundToInt(SliderRow(listing, Settings.personaCoreRecipeMinSkill, 0f, 20f));
            }

            EndSection(listing);

            BeginSection(listing, "PWU_SettingsHaulPlanner".Translate());

            DrawHaulPlannerOption(listing,
                HaulPlannerKind.Sequential,
                "PWU_HaulPlannerSequential".Translate() + "PWU_VanillaSuffix".Translate(),
                "PWU_HaulPlannerSequentialDesc".Translate());

            listing.Gap(OptionGap);

            DrawHaulPlannerOption(listing,
                HaulPlannerKind.Sweep,
                "PWU_HaulPlannerSweep".Translate() + "PWU_DefaultSuffix".Translate(),
                "PWU_HaulPlannerSweepDesc".Translate());

            listing.Gap(OptionGap);

            DrawHaulPlannerOption(listing,
                HaulPlannerKind.Thorough,
                "PWU_HaulPlannerThorough".Translate() + "PWU_ExperimentalSuffix".Translate(),
                "PWU_HaulPlannerThoroughDesc".Translate());

            EndSection(listing);

            BeginSection(listing, "PWU_SettingsMiscellaneous".Translate());

            listing.CheckboxLabeled(
                "PWU_EnableGroundCustomization".Translate(),
                ref Settings.enableGroundCustomization,
                "PWU_EnableGroundCustomizationDesc".Translate(
                    StateWord(Defaults.enableGroundCustomization)).Resolve());

            listing.Gap(RowGap);

            listing.CheckboxLabeled(
                "PWU_EnforceMaxTraitLimit".Translate(),
                ref Settings.enforceMaxTraitLimit,
                "PWU_EnforceMaxTraitLimitDesc".Translate(
                    TraitValidationUtility.MaxTraits,
                    StateWord(Defaults.enforceMaxTraitLimit)).Resolve());

            listing.Gap(RowGap);

            listing.CheckboxLabeled(
                "PWU_EnforceSoleTrait".Translate(),
                ref Settings.enforceCanGenerateAlone,
                "PWU_EnforceSoleTraitDesc".Translate(StateWord(Defaults.enforceCanGenerateAlone)).Resolve());

            EndSection(listing);

            BeginSection(listing, "PWU_SettingsVpweIntegration".Translate());

            // Locked off without the framework's texture surface, never
            // hidden, so the player can see what the integration offers. The
            // label names the requirement only while Vanilla Expanded
            // Framework itself is missing. With it active but the reflection
            // surface unresolved (logged at startup) the row is locked with
            // no suffix, since the requirement it would name is met. The
            // tooltip names both mods in their colours either way.
            bool surface = VPWEIntegration.UiSurfaceAvailable;
            string vefName = VPWEIntegration.VefModName.Colorize(VefColor);
            string vpweName = VPWEIntegration.VpweModName.Colorize(VpweColor);
            TaggedString integrateLabel = "PWU_IntegrateVpweCustomization".Translate();
            if (!surface && !ModDetection.IsActive(VPWEIntegration.VefPackageId))
                integrateLabel += "PWU_RequiresSuffix".Translate(vefName);
            CheckboxRow(listing,
                integrateLabel.Resolve(),
                "PWU_IntegrateVpweCustomizationDesc".Translate(
                    vpweName,
                    vefName,
                    StateWord(Defaults.integrateVpweCustomization)).Resolve(),
                ref Settings.integrateVpweCustomization,
                forced: surface ? (bool?)null : false);

            EndSection(listing);

            // Room under the last section, so its final row scrolls clear of
            // the bottom edge.
            listing.Gap(SectionGap);

            Text.Font = prev;
            settingsHeight = listing.CurHeight;
            listing.End();
            Widgets.EndScrollView();

            if (Widgets.ButtonText(buttonRect, "RestoreToDefaultSettings".Translate()))
            {
                Settings.ResetToDefaults();
                skillCheckExpanded = null;
            }
        }

        // Every row sits one step in from its section heading, so the rows
        // read as the heading's children; the nested group below (the skill
        // check) adds its own indent on top of it.
        private const float SectionIndent = 16f;

        // The window's vertical rhythm, tightest first. Every gap in the
        // listing is one of these four, and each sits between two rows, never
        // after a row as part of drawing it, so how far a row is from its
        // neighbour depends on how the two are related and not on which
        // helper drew them.
        //   OptionGap:  a radio group's label and its options, and a radio
        //               row and the slider that belongs to it
        //   HeadingGap: a section heading and its first row
        //   RowGap:     one setting and the next
        //   SectionGap: a section's last row and the next heading
        private const float OptionGap = 4f;
        private const float HeadingGap = 6f;
        private const float RowGap = 12f;
        private const float SectionGap = 30f;

        // The height a slider row takes. Listing_Standard.Slider takes 22,
        // but Widgets.HorizontalSlider draws its rail 2 to 10 down whatever
        // rect it is given, with the handle over it at 0 to 12 (identical on
        // 1.6 and 1.7). That leaves 12 empty under the rail where a line of
        // text has about 6 under its baseline, so the same gap reads wider
        // after a slider than after a checkbox. 16 leaves the rail that 6.
        private const float SliderHeight = 16f;

        // A section heading, then the indent its rows share until EndSection.
        // Leaves the font at Small, which every row is drawn in.
        private static void BeginSection(Listing_Standard listing, string heading)
        {
            Text.Font = GameFont.Medium;
            listing.Label(heading);
            Text.Font = GameFont.Small;
            listing.Gap(HeadingGap);
            IndentRows(listing, SectionIndent);
        }

        private static void EndSection(Listing_Standard listing)
        {
            OutdentRows(listing, SectionIndent);
            listing.Gap(SectionGap);
        }

        // The rect for one slider, followed by the listing's own row spacing
        // like every Listing_Standard row, so a slider that closes a block
        // leaves the same space behind it as any other row would.
        private static Rect SliderRect(Listing_Standard listing)
        {
            Rect rect = listing.GetRect(SliderHeight);
            listing.Gap(listing.verticalSpacing);
            return rect;
        }

        // Listing_Standard.Slider at this window's slider height.
        private static float SliderRow(Listing_Standard listing, float value, float min, float max)
        {
            return Widgets.HorizontalSlider(SliderRect(listing), value, min, max);
        }

        // Listing.Indent moves only the left edge, and every row is laid out
        // ColumnWidth wide from it (Listing.GetRect; identical on 1.6 and
        // 1.7), so the width has to come off as well or the row's right edge,
        // and with it the checkbox, the radio button or the end of the slider,
        // runs past the rows that are not indented. Rows drawn through
        // listing.GetRect or the Listing_Standard widgets need nothing more.
        private static void IndentRows(Listing_Standard listing, float width)
        {
            listing.Indent(width);
            listing.ColumnWidth -= width;
        }

        private static void OutdentRows(Listing_Standard listing, float width)
        {
            listing.ColumnWidth += width;
            listing.Outdent(width);
        }

        // The optional skill prerequisite, behind a "Require minimum skill"
        // checkbox that expands three radio groups (who is checked, which
        // skill, what is demanded: recipe, tech tier, expertise, or a flat
        // minimum) and the flat-minimum slider. Unticking the
        // checkbox resets the subject to "no one" and collapses the section;
        // ticking it only expands (the subject stays "no one" until the player
        // picks one). Picking "no one" from the radio group does not collapse
        // the section; only reopening the dialog re-derives the expanded state.
        //
        // Within the section the skill and requirement groups and the slider
        // render inert while the subject is "no one"; the slider is also inert
        // unless the flat kind is in force. The expertise row is locked when
        // the selected skill's expertise is unavailable (no Vanilla Skills
        // Expanded, or VSE without the DLC it gates that expertise on): shown
        // unselected, with the requirement in its label. When it is
        // nonetheless the stored selection the flat row simply renders as
        // active at the fallback level, mirroring what
        // SkillCheckRules.EffectiveKind enforces, without touching the stored
        // value, so installing VSE later restores the player's intent.
        private const float SkillCheckLabelIndent = 16f;
        private const float SkillCheckOptionIndent = 32f;

        private static void DrawSkillCheckSettings(Listing_Standard listing)
        {
            if (skillCheckExpanded == null)
                skillCheckExpanded = SkillCheckRules.Enabled;

            bool expanded = skillCheckExpanded.Value;
            listing.CheckboxLabeled("PWU_SkillCheckEnable".Translate(), ref expanded,
                "PWU_SkillCheckEnableDesc".Translate(
                    StateWord(Defaults.skillCheckSubject != SkillCheckSubject.None)).Resolve());
            if (expanded != skillCheckExpanded.Value)
            {
                skillCheckExpanded = expanded;
                if (!expanded)
                    Settings.skillCheckSubject = SkillCheckSubject.None;
            }
            if (!expanded)
                return;

            listing.Gap(RowGap);
            IndentRows(listing, SkillCheckLabelIndent);
            float optionTab = SkillCheckOptionIndent - SkillCheckLabelIndent;

            listing.Label("PWU_SkillCheckSubject".Translate(),
                tooltip: "PWU_SkillCheckSubjectDesc".Translate());

            DrawSubjectOption(listing, SkillCheckSubject.None,
                "PWU_SkillCheckSubjectNone".Translate() + "PWU_DefaultSuffix".Translate(),
                "PWU_SkillCheckSubjectNoneDesc".Translate(), optionTab);
            DrawSubjectOption(listing, SkillCheckSubject.CustomizingPawn,
                "PWU_SkillCheckSubjectPawn".Translate(),
                "PWU_SkillCheckSubjectPawnDesc".Translate(), optionTab);
            DrawSubjectOption(listing, SkillCheckSubject.BestOnMap,
                "PWU_SkillCheckSubjectMap".Translate(),
                "PWU_SkillCheckSubjectMapDesc".Translate(), optionTab);
            DrawSubjectOption(listing, SkillCheckSubject.BestAnywhere,
                "PWU_SkillCheckSubjectWorld".Translate(),
                "PWU_SkillCheckSubjectWorldDesc".Translate(), optionTab);

            listing.Gap(RowGap);

            bool enabled = SkillCheckRules.Enabled;
            string inertTip = "PWU_SkillCheckNoEffect".Translate();
            SkillCheckSkill skill = Settings.skillCheckSkill;
            Color prevColor = GUI.color;

            // Which skill. Radio labels are vanilla's own skill labels, taken
            // from skillLabel exactly as the skills tab (SkillUI) does, so the
            // rows match it in every language and agree with the lowercase
            // {0} the requirement row and rejection messages inject.
            DrawGroupLabel(listing, "PWU_SkillCheckSkill", "PWU_SkillCheckSkillDesc", enabled, inertTip);

            if (DrawRadioOption(listing,
                SkillCheckRules.SkillDefFor(SkillCheckSkill.Intellectual).skillLabel.CapitalizeFirst()
                    + "PWU_DefaultSuffix".Translate(),
                enabled ? "PWU_SkillCheckSkillIntellectualDesc".Translate() : inertTip,
                active: skill == SkillCheckSkill.Intellectual,
                enabled: enabled, tabIn: optionTab))
            {
                Settings.skillCheckSkill = skill = SkillCheckSkill.Intellectual;
            }

            if (DrawRadioOption(listing,
                SkillCheckRules.SkillDefFor(SkillCheckSkill.Crafting).skillLabel.CapitalizeFirst(),
                enabled ? "PWU_SkillCheckSkillCraftingDesc".Translate() : inertTip,
                active: skill == SkillCheckSkill.Crafting,
                enabled: enabled, tabIn: optionTab))
            {
                Settings.skillCheckSkill = skill = SkillCheckSkill.Crafting;
            }

            listing.Gap(RowGap);

            // What is demanded. Evaluated after the skill group so a click
            // there is reflected in the same frame.
            SkillCheckKind effective = SkillCheckRules.EffectiveKind(out int flatLevel);
            string skillLabel = SkillCheckRules.SkillDefFor(skill).skillLabel;
            string tierSummary = enabled ? TechTierSummary() : null;

            DrawGroupLabel(listing, "PWU_SkillCheckKind", "PWU_SkillCheckKindDesc", enabled, inertTip);

            if (DrawRadioOption(listing,
                "PWU_SkillCheckKindRecipe".Translate() + "PWU_DefaultSuffix".Translate(),
                enabled ? "PWU_SkillCheckKindRecipeDesc".Translate(tierSummary) : inertTip,
                active: effective == SkillCheckKind.RecipeOrTechTier,
                enabled: enabled, tabIn: optionTab))
            {
                Settings.skillCheckKind = SkillCheckKind.RecipeOrTechTier;
            }

            if (DrawRadioOption(listing,
                "PWU_SkillCheckKindTechTier".Translate(TechTierLevels()),
                enabled ? "PWU_SkillCheckKindTechTierDesc".Translate(tierSummary) : inertTip,
                active: effective == SkillCheckKind.TechTier,
                enabled: enabled, tabIn: optionTab))
            {
                Settings.skillCheckKind = SkillCheckKind.TechTier;
            }

            // Locked when the paired expertise can't be checked, never
            // hidden, so the player can see what the integration offers. A
            // stored expertise selection then shows as the flat row active at
            // the fallback level (see the summary comment above), which leaves
            // this row unselected, and is kept for when the expertise returns.
            // The requirement is named only while it is missing, the highest
            // blocker first: VSE itself, else Ideology (VSE ships the hacking
            // expertise only with it); the tooltip credits VSE either way.
            // With VSE active but its API unresolved (logged at startup) the
            // row is locked with no suffix, since the requirement it would
            // name is met.
            bool expertiseAvailable = SkillCheckRules.ExpertiseAvailableFor(skill);
            string expertiseLabel = SkillCheckRules.ExpertiseLabelFor(skill);
            string vseName = VanillaSkillsExpandedIntegration.ModName.Colorize(VseColor);
            TaggedString expertiseRowLabel =
                "PWU_SkillCheckKindExpertise".Translate(expertiseLabel).CapitalizeFirst();
            if (!ModDetection.IsActive(VanillaSkillsExpandedIntegration.PackageId))
            {
                expertiseRowLabel += "PWU_RequiresSuffix".Translate(vseName);
            }
            else if (!expertiseAvailable && skill == SkillCheckSkill.Intellectual
                && !ModsConfig.IdeologyActive)
            {
                expertiseRowLabel += "PWU_RequiresSuffix".Translate(
                    IdeologyName().Colorize(IdeologyColor));
            }
            if (DrawRadioOption(listing,
                expertiseRowLabel.Resolve(),
                enabled
                    ? "PWU_SkillCheckKindExpertiseDesc".Translate(expertiseLabel, vseName).Resolve()
                    : inertTip,
                active: effective == SkillCheckKind.Expertise,
                enabled: enabled && expertiseAvailable, tabIn: optionTab))
            {
                Settings.skillCheckKind = SkillCheckKind.Expertise;
            }

            // The flat row sits last so its slider closes the group instead of
            // splitting it. The radio label doubles as the slider's value label
            // (no "(default)" suffix here: on a radio row it would read as the
            // default option rather than the default level).
            string flatLabel = "PWU_SkillCheckKindFlat".Translate(skillLabel, flatLevel).CapitalizeFirst();
            string flatTip = enabled
                ? "PWU_SkillCheckKindFlatDesc".Translate(skillLabel, Defaults.skillCheckMinimumLevel)
                : inertTip;
            // Clicking the row also writes the displayed level: under the
            // expertise fallback that is the fallback level, not the slider's,
            // and silently dropping to the slider value on "confirm" would
            // change what the check enforces.
            if (DrawRadioOption(listing, flatLabel, flatTip,
                active: effective == SkillCheckKind.FlatMinimum,
                enabled: enabled, tabIn: optionTab))
            {
                Settings.skillCheckMinimumLevel = flatLevel;
                Settings.skillCheckKind = SkillCheckKind.FlatMinimum;
            }

            // Slider indented under its radio row's label. Live whenever the
            // group is, and touching it (a press over it or a value change)
            // also selects the flat kind, so the player needn't click the radio
            // first (under the expertise fallback that makes the displayed
            // fallback level the permanent choice). With the group inert
            // (subject "no one") the slider is grey and non-interactive, and
            // never re-enables anything.
            listing.Gap(OptionGap);
            Rect sliderRect = SliderRect(listing);
            sliderRect.xMin += optionTab + 12f;
            if (enabled)
            {
                // Read before the slider consumes the event.
                bool pressed = Event.current.type == EventType.MouseDown
                    && Event.current.button == 0 && Mouse.IsOver(sliderRect);
                int chosen = Mathf.RoundToInt(Widgets.HorizontalSlider(sliderRect, flatLevel,
                    SkillCheckRules.MinFlatLevel, SkillCheckRules.MaxFlatLevel));
                if (pressed || chosen != flatLevel)
                {
                    Settings.skillCheckMinimumLevel = chosen;
                    Settings.skillCheckKind = SkillCheckKind.FlatMinimum;
                }
                if (effective != SkillCheckKind.FlatMinimum)
                    TooltipHandler.TipRegion(sliderRect, "PWU_SkillCheckFlatSliderSelects".Translate());
            }
            else
            {
                GUI.color = Color.gray;
                Widgets.HorizontalSlider(sliderRect, flatLevel,
                    SkillCheckRules.MinFlatLevel, SkillCheckRules.MaxFlatLevel);
                GUI.color = prevColor;
                TooltipHandler.TipRegion(sliderRect, inertTip);
            }

            OutdentRows(listing, SkillCheckLabelIndent);
        }

        // The per-tier minimums for the radio tooltips ("neolithic 4, medieval
        // 5, ..."), read from the rule table so the text can't drift from the
        // behaviour.
        private static string TechTierSummary()
        {
            TechLevel[] tiers = SkillCheckRules.TechTiers;
            var parts = new string[tiers.Length];
            for (int i = 0; i < tiers.Length; i++)
            {
                parts[i] = "PWU_SkillCheckTierEntry".Translate(
                    tiers[i].ToStringHuman(),
                    SkillCheckRules.TechTierMinimumSkill(tiers[i]));
            }
            return string.Join(", ", parts);
        }

        // The same table compressed for the tech-level radio label
        // ("4/5/7/9/12/15"), lowest tier first.
        private static string TechTierLevels()
        {
            TechLevel[] tiers = SkillCheckRules.TechTiers;
            var parts = new string[tiers.Length];
            for (int i = 0; i < tiers.Length; i++)
                parts[i] = SkillCheckRules.TechTierMinimumSkill(tiers[i]).ToString();
            return string.Join("/", parts);
        }

        // A checkbox's default as its tooltip names it, in the colours of the
        // box's two states. Colorize returns a tagged plain string, so the
        // composed tooltip needs Resolve() rather than the implicit
        // TaggedString-to-string conversion, which strips the colour tags.
        private static string StateWord(bool enabled) => enabled
            ? "PWU_Enabled".Translate().Colorize(Color.green)
            : "PWU_Disabled".Translate().Colorize(ColorLibrary.RedReadable);

        // Ideology's name as the game localizes it, from its ExpansionDef, which
        // Core ships whether or not the DLC is owned (so the fallback is never
        // reached). The lookup is our own, case-insensitive one:
        // ModLister.GetExpansionWithIdentifier compares linkedMod
        // ("Ludeon.RimWorld.Ideology") exactly, so the lowercase
        // ModContentPack.IdeologyModPackageId never matches it
        // (decompile-verified on 1.6 and 1.7).
        private static string IdeologyName()
        {
            foreach (ExpansionDef expansion in ModLister.AllExpansions)
            {
                if (string.Equals(expansion.linkedMod, ModContentPack.IdeologyModPackageId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return expansion.label;
                }
            }
            return "Ideology";
        }

        // A checkbox row that can be locked (the family settings rules'
        // model). forced: null for a live row; false for one a missing mod or
        // DLC locks off; true for one another setting holds on. A locked row
        // shows the forced value, never the stored one, so a greyed box cannot
        // read as an integration that is running; it ignores clicks and never
        // writes the stored field, so the player's choice returns once the row
        // unlocks. The whole row is greyed, because
        // Widgets.CheckboxLabeled(disabled: true) greys only the box. Laid out
        // as Listing_Standard.CheckboxLabeled lays out the live rows around
        // it.
        private static void CheckboxRow(
            Listing_Standard listing, string label, string tooltip, ref bool value,
            bool? forced = null)
        {
            if (!(forced is bool shown))
            {
                listing.CheckboxLabeled(label, ref value, tooltip);
                return;
            }

            Rect rect = listing.GetRect(Text.CalcHeight(label, listing.ColumnWidth));
            Widgets.DrawHighlightIfMouseover(rect);
            TooltipHandler.TipRegion(rect, tooltip);
            Color prevColor = GUI.color;
            GUI.color = Widgets.InactiveColor;
            Widgets.CheckboxLabeled(rect, label, ref shown, disabled: true);
            GUI.color = prevColor;
            listing.Gap(listing.verticalSpacing);
        }

        // Heading of a radio group that renders inert (grey, with the inert
        // tip) while the skill check applies to no one. The group's first
        // option leads with its own gap (see DrawRadioOption).
        private static void DrawGroupLabel(
            Listing_Standard listing, string labelKey, string descKey, bool enabled, string inertTip)
        {
            Color prevColor = GUI.color;
            if (!enabled)
                GUI.color = Color.gray;
            listing.Label(labelKey.Translate(), tooltip: enabled ? descKey.Translate() : inertTip);
            GUI.color = prevColor;
        }

        private static void DrawSubjectOption(
            Listing_Standard listing, SkillCheckSubject subject, string label, string tooltip,
            float tabIn)
        {
            if (DrawRadioOption(listing, label, tooltip,
                active: Settings.skillCheckSubject == subject, enabled: true, tabIn: tabIn))
            {
                Settings.skillCheckSubject = subject;
            }
        }

        // One radio row of a labelled group, led by the option gap so the
        // first option sits as far under the group's label as the options sit
        // from each other, and the last leaves nothing behind it. Disabled
        // rows render in vanilla's subtle grey and ignore clicks
        // (Widgets.RadioButtonLabeled still reports the click, so the enabled
        // check lives here). Returns true when an enabled row was clicked.
        private static bool DrawRadioOption(
            Listing_Standard listing, string label, string tooltip, bool active, bool enabled,
            float tabIn = 0f)
        {
            listing.Gap(OptionGap);
            bool clicked = listing.RadioButton(label, active, tabIn, tooltip, null, disabled: !enabled);
            return clicked && enabled;
        }

        // A grayed, non-interactive slider row for a setting that currently has
        // no effect, with the explanation as a tooltip over the label and the
        // slider.
        private static void DrawInertSlider(
            Listing_Standard listing, string label, float value, float min, float max,
            string tooltip)
        {
            Color prevColor = GUI.color;
            GUI.color = Color.gray;
            listing.Label(label, tooltip: tooltip);
            Rect sliderRect = SliderRect(listing);
            Widgets.HorizontalSlider(sliderRect, value, min, max);
            TooltipHandler.TipRegion(sliderRect, tooltip);
            GUI.color = prevColor;
        }

        // Renders one row of the haul-planner radio group. Selecting an option
        // flips Settings.haulPlannerKind to that value. The label is passed
        // in fully composed (including any "(default)" / "(vanilla)" suffix).
        private static void DrawHaulPlannerOption(
            Listing_Standard listing,
            HaulPlannerKind kind,
            string label,
            string tooltip)
        {
            bool active = Settings.haulPlannerKind == kind;
            if (listing.RadioButton(label, active, tabIn: 0f, tooltip: tooltip))
            {
                Settings.haulPlannerKind = kind;
            }
        }

        // Renders the live per-quality component-cost table below the three
        // cost sliders: one row per QualityCategory (Awful through
        // Legendary), recomputed every frame from the current (possibly unsaved)
        // slider values via TraitCostUtility.ComponentCostForQuality
        // so it never drifts out of sync with the sliders above it.
        // Rows below the minimum-quality prerequisite show a dash instead of a
        // number, since those weapons can't be customized at any price.
        private static void DrawCostTable(Listing_Standard listing)
        {
            const float rowHeight = 24f;
            const float qualityColumnWidth = 160f;

            var qualities = (QualityCategory[])System.Enum.GetValues(typeof(QualityCategory));
            for (int i = 0; i < qualities.Length; i++)
            {
                QualityCategory quality = qualities[i];
                Rect rowRect = listing.GetRect(rowHeight);

                // Subtle alternating shading — cheap (one extra draw call per
                // row) and helps the eye track seven rows of numbers.
                if (i % 2 == 1)
                    Widgets.DrawLightHighlight(rowRect);

                Rect qualityRect = new Rect(rowRect.x, rowRect.y, qualityColumnWidth, rowRect.height);
                Rect countRect = new Rect(
                    rowRect.x + qualityColumnWidth, rowRect.y,
                    rowRect.width - qualityColumnWidth, rowRect.height);

                // Awful means "no restriction", matching CustomizationRules.
                bool belowMinimum = Settings.minimumQuality > QualityCategory.Awful
                    && quality < Settings.minimumQuality;

                string countLabel;
                if (belowMinimum)
                {
                    countLabel = "PWU_CostTableNotApplicable".Translate();
                    TooltipHandler.TipRegion(
                        rowRect,
                        "PWU_CostTableNotApplicableDesc".Translate(Settings.minimumQuality.GetLabel()));
                }
                else
                {
                    countLabel = TraitCostUtility.ComponentCostForQuality(
                        quality,
                        Settings.traitChangeBaseComponentCost,
                        Settings.traitChangeQualitySurchargeThreshold,
                        Settings.traitChangeQualitySurchargePerLevel).ToString();
                }

                Color prevColor = GUI.color;
                if (belowMinimum)
                    GUI.color = Color.gray;
                Widgets.Label(qualityRect, quality.GetLabel().CapitalizeFirst());
                Widgets.Label(countRect, countLabel);
                GUI.color = prevColor;
            }
        }
    }
}
