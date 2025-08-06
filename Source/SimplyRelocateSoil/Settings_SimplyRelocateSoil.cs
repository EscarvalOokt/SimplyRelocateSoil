using Verse;

namespace SimplyRelocateSoil
{
    internal class Settings_SimplyRelocateSoil : ModSettings
    {
        public int BagsStackLimit = 1;
        public override void ExposeData()
        {
            Scribe_Values.Look(ref BagsStackLimit, "BagsStackLimit", 1);
            base.ExposeData();
        }
    }
}