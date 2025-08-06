using Verse;

namespace SimplyRelocateSoil
{
    internal class Thing_SoilBag : ThingWithComps
    {
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            if (def.stackLimit != Mod_SimplyRelocateSoil.Settings.BagsStackLimit)
            {
                Log.Message($"[SimplyRelocateSoil] Updating stack limit from {def.stackLimit} to {Mod_SimplyRelocateSoil.Settings.BagsStackLimit} for {def.defName}");
                def.stackLimit = Mod_SimplyRelocateSoil.Settings.BagsStackLimit;
            }
        }
    }
}