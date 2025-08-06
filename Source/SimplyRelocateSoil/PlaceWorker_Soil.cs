using RimWorld;
using Verse;

namespace SimplyRelocateSoil
{
    internal class PlaceWorker_Soil : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing thingToIgnore = null, Thing thing = null)
        {
            if (!loc.InBounds(map) || loc.Fogged(map))
                return false;

            if (map.designationManager.DesignationAt(loc, DefOf_SimplyRelocateSoil.Designation_Dig) != null)
                return "SimplyRelocateSoil.AlreadyMarked".Translate();

            if (loc.GetEdifice(map) != null)
                return "SimplyRelocateSoil.Building".Translate();

            var terrainType = loc.GetTerrain(map);
            if (terrainType.categoryType != TerrainDef.TerrainCategoryType.Stone)
                return "SimplyRelocateSoil.DesignateStone".Translate();

            return true;
        }
    }
}