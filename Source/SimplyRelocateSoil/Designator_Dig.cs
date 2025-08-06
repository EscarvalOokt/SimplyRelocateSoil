using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace SimplyRelocateSoil
{
    internal class Designator_Dig : Designator_Cells
    {
        private static readonly HashSet<string> _validDefs = new HashSet<string>() {
            "Soil", "SoilRich", "Gravel", "MossyTerrain",
            "Sand", "Riverbank", "GlowforestSoil", "GrasslandSoil"
        };
        
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.FilledRectangle;
        public override bool DragDrawMeasurements => true;

        public Designator_Dig()
        {
            defaultLabel = "SimplyRelocateSoil.DesignatorLabel".Translate();
            defaultDesc = "SimplyRelocateSoil.DesignatorDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("Shovel");
            useMouseIcon = true;
            soundDragSustain = SoundDefOf.Designate_DragStandard;
            soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            soundSucceeded = SoundDefOf.Designate_SmoothSurface;
        }

        public override AcceptanceReport CanDesignateThing(Thing t) =>
            false;
        public override AcceptanceReport CanDesignateCell(IntVec3 cell)
        {
            if (!cell.InBounds(Map) || cell.Fogged(Map))
                return false;

            if (Map.designationManager.DesignationAt(cell, DefOf_SimplyRelocateSoil.Designation_Dig) != null)
                return "SimplyRelocateSoil.AlreadyMarked".Translate();

            if (cell.GetEdifice(Map) != null)
                return "SimplyRelocateSoil.Building".Translate();

            var defName = cell.GetTerrain(Map).defName;
            if (!_validDefs.Contains(defName))
                return "SimplyRelocateSoil.DesignateDrySoil".Translate();

            return true;
        }
        public override void DesignateSingleCell(IntVec3 c) =>
            Map.designationManager.AddDesignation(new Designation(c, DefOf_SimplyRelocateSoil.Designation_Dig));
        public override void SelectedUpdate() =>
            GenUI.RenderMouseoverBracket();
    }
}