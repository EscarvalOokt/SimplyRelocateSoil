using RimWorld;
using Verse;

namespace SimplyRelocateSoil
{
    [DefOf]
    internal static class DefOf_SimplyRelocateSoil
    {
        public static DesignationDef Designation_Dig;
        public static JobDef Job_Dig;
        
        static DefOf_SimplyRelocateSoil()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DefOf_SimplyRelocateSoil));
        }
    }
}