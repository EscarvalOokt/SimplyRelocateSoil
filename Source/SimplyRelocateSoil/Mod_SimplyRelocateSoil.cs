using System.Linq;
using UnityEngine;
using Verse;

namespace SimplyRelocateSoil
{
    internal class Mod_SimplyRelocateSoil : Mod
    {
        private string _buffer_BagsStackLimit;

        public static Settings_SimplyRelocateSoil Settings;

        public Mod_SimplyRelocateSoil(ModContentPack content) : base(content)
        {
            Settings = GetSettings<Settings_SimplyRelocateSoil>();
            _buffer_BagsStackLimit = Settings.BagsStackLimit.ToString();
            Log.Message($"[SimplyRelocateSoil] Initialized");
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("SimplyRelocateSoil.StackSizeLabel".Translate());
            listing.IntEntry(ref Settings.BagsStackLimit, ref _buffer_BagsStackLimit);

            int clamped = Mathf.Clamp(Settings.BagsStackLimit, 1, 100);
            if (clamped != Settings.BagsStackLimit)
            {
                Settings.BagsStackLimit = clamped;
                _buffer_BagsStackLimit = clamped.ToString();
            }

            listing.End();
        }

        public override void WriteSettings()
        {
            base.WriteSettings();
            ApplyStackLimits();
        }
        public override string SettingsCategory() =>
            "Simply Relocate Soil";

        private void ApplyStackLimits()
        {
            var soilCategory = ThingCategoryDef.Named("Soils");

            var defs = DefDatabase<ThingDef>.AllDefs
                .Where(d => d.thingCategories != null && d.thingCategories.Contains(soilCategory));

            foreach (var def in defs)
            {
                def.stackLimit = Settings.BagsStackLimit;
                Log.Message($"[SimplyRelocateSoil] Applied stackLimit {Settings.BagsStackLimit} to ThingDef {def.defName}");
            }

            var maps = Find.Maps;
            if (maps is null) return;

            foreach (var map in maps)
                RefreshSpawnedBags(map);
        }
        private void RefreshSpawnedBags(Map map)
        {
            foreach (Thing thing in map.listerThings.AllThings)
            {
                if (thing is Thing_SoilBag)
                {
                    thing.stackCount++;
                    thing.stackCount--;
                }
            }
        }
    }
}