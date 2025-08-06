using RimWorld;
using Verse;
using Verse.AI;

namespace SimplyRelocateSoil
{
    internal class WorkGiver_Dig : WorkGiver_ConstructAffectFloor
    {
        public override PathEndMode PathEndMode =>
            PathEndMode.Touch;

        protected override DesignationDef DesDef =>
            DefOf_SimplyRelocateSoil.Designation_Dig;
        
        public override Job JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false) =>
            JobMaker.MakeJob(DefOf_SimplyRelocateSoil.Job_Dig, cell);
    }
}