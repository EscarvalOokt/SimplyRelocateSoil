using CMS;
using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace SimplyRelocateSoil
{
    internal class JobDriver_Dig : JobDriver_AffectFloor
    {
        private float _workLeft;
        private float _workDone;

        protected override int BaseWorkAmount =>
            2800;
        protected override DesignationDef DesDef =>
            DefOf_SimplyRelocateSoil.Designation_Dig;
        protected override StatDef SpeedStat =>
            StatDefOf.PlantWorkSpeed;

        public JobDriver_Dig()
        {
            clearSnow = true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            Plant plant = null;
            foreach (Thing thing in base.Map.thingGrid.ThingsAt(base.TargetLocA))
            {
                if (thing is Plant p)
                {
                    plant = p;
                    break;
                }
            }
            if (plant != null)
            {
                job.targetB = plant;
                yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);
                foreach (Toil item in CutPlant())
                {
                    yield return item;
                }
            }
            this.FailOn(() => !job.ignoreDesignations && base.Map.designationManager.DesignationAt(base.TargetLocA, DesDef) == null);
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);
            Toil doWork = ToilMaker.MakeToil("Dig");
            doWork.initAction = delegate
            {
                _workLeft = BaseWorkAmount;
            };
            doWork.tickAction = delegate
            {
                float num = ((SpeedStat != null && !SpeedStat.Worker.IsDisabledFor(doWork.actor)) ? doWork.actor.GetStatValue(SpeedStat) : 1f);
                num *= 1.7f;
                _workLeft -= num;
                doWork.actor.skills?.Learn(SkillDefOf.Plants, 0.1f);
                if (_workLeft < 0f)
                {
                    DoEffect(base.TargetLocA);
                    base.Map.designationManager.DesignationAt(base.TargetLocA, DesDef)?.Delete();
                    doWork.actor.jobs.curDriver.ReadyForNextToil();
                }
            };
            doWork.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            doWork.WithProgressBar(TargetIndex.A, () => 1f - _workLeft / (float)BaseWorkAmount);
            doWork.defaultCompleteMode = ToilCompleteMode.Never;
            doWork.WithEffect(EffecterDefOf.ConstructDirt, TargetIndex.A);
            doWork.PlaySustainerOrSound(SoundDefOf.Interact_ConstructDirt);
            doWork.activeSkill = () => SkillDefOf.Plants;
            yield return doWork;
        }
        protected override void DoEffect(IntVec3 c)
        {
            string bagDefName;
            switch (TargetLocA.GetTerrain(Map).defName)
            {
                case "SoilRich":
                case "Riverbank":
                    bagDefName = "SimplyRelocateSoil_RichSoilBag";
                    break;
                case "Soil":
                case "MossyTerrain":
                case "GlowforestSoil":
                case "GrasslandSoil":
                    bagDefName = "SimplyRelocateSoil_SoilBag";
                    break;
                case "Gravel":
                    bagDefName = "SimplyRelocateSoil_GravelBag";
                    break;
                default:
                    bagDefName = "SimplyRelocateSoil_SandBag";
                    break;
            }

            var bag = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(bagDefName));
            GenPlace.TryPlaceThing(bag, TargetLocA, pawn.Map, ThingPlaceMode.Near, null, null, default(Rot4));
            Map.snowGrid.SetDepth(TargetLocA, 0f);

            var terrainDefName = Map.GetComponent<MapComponent_StoneGrid>().StoneTerrainAt(c).defName;
            Map.terrainGrid.SetTerrain(c, DefDatabase<TerrainDef>.GetNamed(terrainDefName));
            FilthMaker.RemoveAllFilth(TargetLocA, Map);
        }

        private IEnumerable<Toil> CutPlant()
        {
            yield return Toils_JobTransforms.MoveCurrentTargetIntoQueue(TargetIndex.B);

            var initExtractTargetFromQueue = Toils_JobTransforms.ClearDespawnedNullOrForbiddenQueuedTargets(TargetIndex.B);
            yield return initExtractTargetFromQueue;
            yield return Toils_JobTransforms.SucceedOnNoTargetInQueue(TargetIndex.B);
            yield return Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch).JumpIfDespawnedOrNullOrForbidden(TargetIndex.B, initExtractTargetFromQueue);

            Plant plant;
            var cut = ToilMaker.MakeToil("Cut");
            cut.tickAction = delegate
            {
                Pawn actor = cut.actor;
                plant = actor.jobs.curJob.GetTarget(TargetIndex.B).Thing as Plant;
                if (plant == null)
                {
                    actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                }
                else
                {
                    actor.skills?.Learn(SkillDefOf.Plants, (plant?.def.plant.harvestedThingDef != null && plant.CanYieldNow()) ? 0.085f : 0f);
                    _workDone += actor.GetStatValue(StatDefOf.PlantWorkSpeed) * Mathf.Lerp(3.3f, 1f, plant.Growth);
                    if (_workDone >= plant.def.plant.harvestWork)
                    {
                        if (plant.def.plant.harvestedThingDef != null)
                        {
                            StatDef stat = ((plant.def.plant.harvestedThingDef.IsDrug || plant.def.plant.drugForHarvestPurposes) ? StatDefOf.DrugHarvestYield : StatDefOf.PlantHarvestYield);
                            float statValue = actor.GetStatValue(stat);
                            if (actor.RaceProps.Humanlike && plant.def.plant.harvestFailable && !plant.Blighted && Rand.Value > statValue)
                            {
                                MoteMaker.ThrowText((pawn.DrawPos + plant.DrawPos) / 2f, base.Map, "TextMote_HarvestFailed".Translate(), 3.65f);
                            }
                            else
                            {
                                int num = plant.YieldNow();
                                if (statValue > 1f)
                                {
                                    num = GenMath.RoundRandom((float)num * statValue);
                                }
                                if (num > 0)
                                {
                                    Thing thing = ThingMaker.MakeThing(plant.def.plant.harvestedThingDef);
                                    thing.stackCount = num;
                                    if (actor.Faction != Faction.OfPlayer)
                                    {
                                        thing.SetForbidden(value: true);
                                    }
                                    Find.QuestManager.Notify_PlantHarvested(actor, thing);
                                    GenPlace.TryPlaceThing(thing, actor.Position, base.Map, ThingPlaceMode.Near, (Action<Thing, int>)null, (Predicate<IntVec3>)null, default(Rot4));
                                    actor.records.Increment(RecordDefOf.PlantsHarvested);
                                }
                                if (plant.HarvestableNow)
                                {
                                    foreach (ThingComp allComp in plant.AllComps)
                                    {
                                        foreach (ThingDefCountClass item in allComp.GetAdditionalHarvestYield())
                                        {
                                            Thing thing2 = ThingMaker.MakeThing(item.thingDef);
                                            thing2.stackCount = item.count;
                                            GenPlace.TryPlaceThing(thing2, actor.Position, base.Map, ThingPlaceMode.Near, (Action<Thing, int>)null, (Predicate<IntVec3>)null, default(Rot4));
                                        }
                                    }
                                }
                            }
                        }
                        plant.def.plant.soundHarvestFinish.PlayOneShot(actor);
                        plant.PlantCollected(pawn, PlantDestructionMode.Cut);
                        _workDone = 0f;
                        ReadyForNextToil();
                    }
                }
            };

            cut.FailOnDespawnedNullOrForbidden(TargetIndex.B);
            cut.FailOnCannotTouch(TargetIndex.B, PathEndMode.Touch);

            cut.defaultCompleteMode = ToilCompleteMode.Never;
            plant = pawn.jobs.curJob.GetTarget(TargetIndex.B).Thing as Plant;
            cut.WithEffect(plant.def.plant.IsTree ? EffecterDefOf.Harvest_Tree : EffecterDefOf.Harvest_Plant, TargetIndex.B);
            cut.WithProgressBar(TargetIndex.A, () => _workDone / plant.def.plant.harvestWork, interpolateBetweenActorAndTarget: true);
            cut.PlaySustainerOrSound(() => plant.def.plant.soundHarvesting);
            cut.activeSkill = () => SkillDefOf.Plants;

            yield return cut;

            var toil2 = Toils_Interact.DestroyThing(TargetIndex.B);
            if (toil2 != null)
                yield return toil2;

            yield return Toils_Jump.Jump(initExtractTargetFromQueue);
        }
    }
}