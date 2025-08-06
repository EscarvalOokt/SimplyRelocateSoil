using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace SimplyRelocateSoil
{
    internal class JobDriver_Dig : JobDriver_AffectFloor
    {
        private const float WorkSpeedMultiplier = 1.7f;
        private const float BasePlantSkillXPPerTick = 0.1f;
        private const float HarvestPlantSkillXP = 0.085f;
        private const float GrowthLerpHigh = 3.3f;
        private const float GrowthLerpLow = 1f;
        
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
            this.FailOn(() => !job.ignoreDesignations && Map.designationManager.DesignationAt(TargetLocA, DesDef) == null);

            foreach (var toil in HandlePlantIfNeeded())
                yield return toil;

            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.Touch);
            yield return CreateDigToil();
        }
        protected override void DoEffect(IntVec3 c) =>
            SoilBagManager.HandleDigEffect(Map, c);

        private IEnumerable<Toil> HandlePlantIfNeeded()
        {
            var plant = GetPlantAtTarget();
            if (plant == null) yield break;

            job.targetB = plant;

            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch);

            foreach (var toil in CutPlant())
                yield return toil;
        }
        private Plant GetPlantAtTarget() =>
            Map.thingGrid.ThingsAt(TargetLocA).OfType<Plant>().FirstOrDefault();
        private Toil CreateDigToil()
        {
            var toil = ToilMaker.MakeToil("Dig");
            toil.initAction = () => _workLeft = BaseWorkAmount;

            toil.tickAction = () =>
            {
                float speed = (SpeedStat != null && !SpeedStat.Worker.IsDisabledFor(toil.actor))
                    ? toil.actor.GetStatValue(SpeedStat)
                    : 1f;

                speed *= WorkSpeedMultiplier;
                _workLeft -= speed;

                toil.actor.skills?.Learn(SkillDefOf.Plants, BasePlantSkillXPPerTick);

                if (_workLeft < 0f)
                {
                    DoEffect(TargetLocA);
                    Map.designationManager.DesignationAt(TargetLocA, DesDef)?.Delete();
                    toil.actor.jobs.curDriver.ReadyForNextToil();
                }
            };

            toil.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            toil.WithProgressBar(TargetIndex.A, () => 1f - _workLeft / BaseWorkAmount);
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.WithEffect(EffecterDefOf.ConstructDirt, TargetIndex.A);
            toil.PlaySustainerOrSound(SoundDefOf.Interact_ConstructDirt);
            toil.activeSkill = () => SkillDefOf.Plants;

            return toil;
        }
        private IEnumerable<Toil> CutPlant()
        {
            yield return SetupHarvestQueue();

            var extractTarget = Toils_JobTransforms.ClearDespawnedNullOrForbiddenQueuedTargets(TargetIndex.B);
            yield return extractTarget;
            yield return Toils_JobTransforms.SucceedOnNoTargetInQueue(TargetIndex.B);
            yield return Toils_JobTransforms.ExtractNextTargetFromQueue(TargetIndex.B);
            yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch)
                                   .JumpIfDespawnedOrNullOrForbidden(TargetIndex.B, extractTarget);

            yield return CreateHarvestToil();

            var destroy = Toils_Interact.DestroyThing(TargetIndex.B);
            if (destroy != null)
                yield return destroy;

            yield return Toils_Jump.Jump(extractTarget);
        }
        private Toil SetupHarvestQueue() =>
            Toils_JobTransforms.MoveCurrentTargetIntoQueue(TargetIndex.B);
        private Toil CreateHarvestToil()
        {
            var cut = ToilMaker.MakeToil("Cut");

            cut.initAction = () => _workDone = 0f;

            cut.tickAction = () =>
            {
                Pawn actor = cut.actor;

                if (!(actor.jobs.curJob.GetTarget(TargetIndex.B).Thing is Plant plant))
                {
                    actor.jobs.EndCurrentJob(JobCondition.Incompletable);
                    return;
                }

                ApplyHarvestWork(actor, plant);
            };

            cut.FailOnDespawnedNullOrForbidden(TargetIndex.B);
            cut.FailOnCannotTouch(TargetIndex.B, PathEndMode.Touch);

            cut.defaultCompleteMode = ToilCompleteMode.Never;

            var plantDef = pawn.jobs.curJob.GetTarget(TargetIndex.B).Thing is Plant p ? p.def.plant : null;
            if (plantDef != null)
            {
                cut.WithEffect(plantDef.IsTree ? EffecterDefOf.Harvest_Tree : EffecterDefOf.Harvest_Plant, TargetIndex.B);
                cut.WithProgressBar(TargetIndex.A, () => _workDone / plantDef.harvestWork, interpolateBetweenActorAndTarget: true);
                cut.PlaySustainerOrSound(() => plantDef.soundHarvesting);
            }

            cut.activeSkill = () => SkillDefOf.Plants;

            return cut;
        }
        private void ApplyHarvestWork(Pawn actor, Plant plant)
        {
            float speed = actor.GetStatValue(StatDefOf.PlantWorkSpeed);
            _workDone += speed * Mathf.Lerp(GrowthLerpHigh, GrowthLerpLow, plant.Growth);

            bool canHarvest = plant.def.plant.harvestedThingDef != null && plant.CanYieldNow();
            if (canHarvest)
                actor.skills?.Learn(SkillDefOf.Plants, HarvestPlantSkillXP);

            if (_workDone < plant.def.plant.harvestWork)
                return;

            if (canHarvest)
                TryHarvest(actor, plant);

            plant.def.plant.soundHarvestFinish.PlayOneShot(actor);
            plant.PlantCollected(pawn, PlantDestructionMode.Cut);
            ReadyForNextToil();
        }
        private void TryHarvest(Pawn actor, Plant plant)
        {
            var def = plant.def.plant;
            var yieldStat = (def.harvestedThingDef.IsDrug || def.drugForHarvestPurposes)
                ? StatDefOf.DrugHarvestYield
                : StatDefOf.PlantHarvestYield;

            float statValue = actor.GetStatValue(yieldStat);

            if (actor.RaceProps.Humanlike && def.harvestFailable && !plant.Blighted && Rand.Value > statValue)
            {
                MoteMaker.ThrowText((pawn.DrawPos + plant.DrawPos) / 2f, Map, "TextMote_HarvestFailed".Translate(), 3.65f);
                return;
            }

            int yield = plant.YieldNow();
            if (statValue > 1f)
                yield = GenMath.RoundRandom(yield * statValue);

            if (yield > 0)
            {
                var product = ThingMaker.MakeThing(def.harvestedThingDef);
                product.stackCount = yield;
                if (actor.Faction != Faction.OfPlayer)
                    product.SetForbidden(true);

                Find.QuestManager.Notify_PlantHarvested(actor, product);
                GenPlace.TryPlaceThing(product, actor.Position, Map, ThingPlaceMode.Near);
                actor.records.Increment(RecordDefOf.PlantsHarvested);
            }

            TryAdditionalYield(actor, plant);
        }
        private void TryAdditionalYield(Pawn actor, Plant plant)
        {
            if (!plant.HarvestableNow) return;

            foreach (var comp in plant.AllComps)
            {
                foreach (var item in comp.GetAdditionalHarvestYield())
                {
                    var bonus = ThingMaker.MakeThing(item.thingDef);
                    bonus.stackCount = item.count;
                    GenPlace.TryPlaceThing(bonus, actor.Position, Map, ThingPlaceMode.Near);
                }
            }
        }
    }
}