using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoWorker
{
    //为穿戴了可储存浓浆装甲的小人寻找浓浆，并支持自动和右键强制装填。
    public class WorkGiver_RefuelGalactogenArmor : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest
        {
            get { return ThingRequest.ForDef(MunoDefDataRef.MunoRace_ConcentratedMulacte); }
        }

        public override PathEndMode PathEndMode
        {
            get { return PathEndMode.ClosestTouch; }
        }

#if RW_1_7
        //没有待装填的装甲时跳过整次浓浆搜索。
        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !CanRefuel(pawn, forced);
        }
#endif

        //判断目标浓浆是否能被当前小人用于装填身上的装甲。
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return t != null && t.def == MunoDefDataRef.MunoRace_ConcentratedMulacte
                && CanRefuel(pawn, forced) && !t.IsForbidden(pawn)
                && pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Deadly);
        }

        //创建将指定浓浆装入当前穿戴装甲的工作。
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Comp_GalactogenStorageArmor comp = GalactogenStorageUtility.FindNextRefuelableApparelStorage(pawn);
            if (comp == null || t == null || t.def != MunoDefDataRef.MunoRace_ConcentratedMulacte)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(MunoDefDataRef.JobDef_RefuelGalactogenArmor, pawn, t);
            job.count = comp.SlotCapacity - comp.SlotCount;
            return job;
        }

        //检查穿戴者能否装填，以及装甲或共享储存罐是否还有空位。
        private static bool CanRefuel(Pawn pawn, bool forced)
        {
            return pawn != null && !pawn.Downed && (forced || !pawn.Drafted)
                && GalactogenStorageUtility.FindNextRefuelableApparelStorage(pawn) != null;
        }
    }
}
