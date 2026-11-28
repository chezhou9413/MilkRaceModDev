using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoDefRef;
using MunoRaceLib.MunoGenes;
using RimWorld;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoJobGiver
{
    //根据乳源质阈值、穿戴装备与汲取模式生成对应的自动收集工作。
    public class JobGiver_AutoMunoMilk : ThinkNode_JobGiver
    {
        //检查小人状态并返回传统自动挤奶或装备自动汲取工作。
        protected override Job TryGiveJob(Pawn pawn)
        {
            ThingComp_Galactogen galactogen = pawn.GetComp<ThingComp_Galactogen>();
            if (!CanStartCollection(pawn, galactogen) || ThingComp_Galactogen.IsCollectionJob(pawn.CurJobDef))
            {
                return null;
            }

            float targetAmount = galactogen.MaxGalactogen * galactogen.AutoGather;
            if (!GalactogenExtractorUtility.HasActiveExtractor(pawn))
            {
                return BuildLegacyMilkJob(pawn, galactogen, targetAmount);
            }

            return GalactogenExtractionUtility.TryCreateJob(pawn, galactogen);
        }

        //检查自动收集所需的小人、乳源质能力、清醒状态、营养与休息条件。
        private static bool CanStartCollection(Pawn pawn, ThingComp_Galactogen galactogen)
        {
            return galactogen != null
                && GalactogenCapabilityUtility.HasGalactogen(pawn)
                && galactogen.autoCollectEnabled
                && pawn.Faction == Faction.OfPlayer
                && !pawn.IsPrisoner
                && !pawn.Dead
                && !pawn.Downed
                && !pawn.Drafted
                && !pawn.InMentalState
                && pawn.Awake()
                && (pawn.needs?.food == null || pawn.needs.food.CurLevelPercentage >= 0.3f)
                && (pawn.needs?.rest == null || pawn.needs.rest.CurLevelPercentage >= 0.25f)
                && !pawn.health.hediffSet.HasHediff(HediffDefOf.Malnutrition);
        }

        //保留未穿戴汲取装备时达到阈值便收集二十五份缪诺乳的原有行为。
        private static Job BuildLegacyMilkJob(Pawn pawn, ThingComp_Galactogen galactogen, float targetAmount)
        {
            if (galactogen.CurrentGalactogen < targetAmount || galactogen.CurrentGalactogen < 1f)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(MunoDefDataRef.JobDriver_SpawnMunoMilk, pawn);
            job.count = 25;
            return job;
        }

    }
}
