using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoWorker
{
    //为使用浓浆武器的小人寻找可供自动或手动装填的浓浆。
    public class WorkGiver_RefuelGalactogenWeapon : WorkGiver_Scanner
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
        //主武器无需手动充能时跳过整次浓浆搜索。
        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !CanRefuel(pawn, forced);
        }
#endif

        //判断当前小人能否使用这堆浓浆装填主武器。
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return t != null && t.def == MunoDefDataRef.MunoRace_ConcentratedMulacte
                && CanRefuel(pawn, forced) && !t.IsForbidden(pawn)
                && pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Deadly);
        }

        //创建将指定浓浆装入当前主武器的工作。
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Comp_GalactogenStorageWeapon comp = GetWeaponComp(pawn);
            if (comp == null || t == null || t.def != MunoDefDataRef.MunoRace_ConcentratedMulacte)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(MunoDefDataRef.JobDef_RefuelGalactogenWeapon, pawn, t);
            job.count = comp.SlotCapacity - comp.SlotCount;
            return job;
        }

        //检查小人能否给当前主武器手动装填浓浆。
        private static bool CanRefuel(Pawn pawn, bool forced)
        {
            if (pawn == null || pawn.Downed || (!forced && pawn.Drafted)) return false;
            Comp_GalactogenStorageWeapon comp = GetWeaponComp(pawn);
            return comp != null && !comp.AutoDrawFromWearer && !comp.SlotFull;
        }

        //获取小人当前主武器上的浓浆储存组件。
        private static Comp_GalactogenStorageWeapon GetWeaponComp(Pawn pawn)
        {
            return pawn?.equipment?.Primary?.GetComp<Comp_GalactogenStorageWeapon>();
        }
    }
}
