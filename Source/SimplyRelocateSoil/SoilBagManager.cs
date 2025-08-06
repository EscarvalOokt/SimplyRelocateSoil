using CMS;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace SimplyRelocateSoil
{
    internal static class SoilBagManager
    {
        private const string DefaultBagDefName = "SimplyRelocateSoil_SandBag";

        private static readonly Dictionary<string, string> _terrainToBagMap = new Dictionary<string, string>()
        {
            { "SoilRich",      "SimplyRelocateSoil_RichSoilBag" },
            { "Riverbank",     "SimplyRelocateSoil_RichSoilBag" },
            { "Soil",          "SimplyRelocateSoil_SoilBag" },
            { "MossyTerrain",  "SimplyRelocateSoil_SoilBag" },
            { "GlowforestSoil","SimplyRelocateSoil_SoilBag" },
            { "GrasslandSoil", "SimplyRelocateSoil_SoilBag" },
            { "Gravel",        "SimplyRelocateSoil_GravelBag" },
            { "Sand",          "SimplyRelocateSoil_SandBag" }
        };

        public static void HandleDigEffect(Map map, IntVec3 cell)
        {
            PlaceSoilBag(map, cell);
            ClearSnow(map, cell);
            RestoreOriginalTerrain(map, cell);
            RemoveFilth(map, cell);
        }

        private static void PlaceSoilBag(Map map, IntVec3 cell)
        {
            string bagDef = GetBagDefNameForTerrain(cell.GetTerrain(map).defName);
            if (bagDef.NullOrEmpty())
            {
                Log.Warning($"[SimplyRelocateSoil] No bag defined for terrain '{cell.GetTerrain(map).defName}'");
                return;
            }

            var thingDef = DefDatabase<ThingDef>.GetNamed(bagDef, errorOnFail: true);
            var bag = ThingMaker.MakeThing(thingDef);
            GenPlace.TryPlaceThing(bag, cell, map, ThingPlaceMode.Near);
        }
        private static void ClearSnow(Map map, IntVec3 cell) =>
            map.snowGrid.SetDepth(cell, 0f);
        private static void RestoreOriginalTerrain(Map map, IntVec3 cell)
        {
            var stoneGrid = map.GetComponent<MapComponent_StoneGrid>();
            if (stoneGrid == null) return;

            var original = stoneGrid.StoneTerrainAt(cell);
            if (original != null)
                map.terrainGrid.SetTerrain(cell, original);
        }
        private static void RemoveFilth(Map map, IntVec3 cell) =>
            FilthMaker.RemoveAllFilth(cell, map);
        private static string GetBagDefNameForTerrain(string terrainDefName) =>
            _terrainToBagMap.TryGetValue(terrainDefName, out var bagDef)
            ? bagDef
            : DefaultBagDefName;
    }
}