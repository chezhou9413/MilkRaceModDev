using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoWorker
{
    //为装备缪诺战略步枪的小人寻找钢铁，并支持自动或右键强制装填战略榴弹。
    public class WorkGiver_ReloadStrategicGrenade : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest
        {
            get { return ThingRequest.ForDef(ThingDefOf.Steel); }
        }

        public override PathEndMode PathEndMode
        {
            get { return PathEndMode.ClosestTouch; }
        }

#if RW_1_7
        //没有待装填的榴弹仓时跳过整次钢铁搜索。
        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            return !CanReload(pawn, forced);
        }
#endif

        //判断目标钢铁是否能被当前小人用于装填战略步枪榴弹仓。
        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return t != null && t.def == ThingDefOf.Steel && CanReload(pawn, forced)
                && !t.IsForbidden(pawn) && pawn.CanReserveAndReach(t, PathEndMode.ClosestTouch, Danger.Deadly);
        }

        //创建将指定钢铁装入当前战略步枪榴弹仓的工作。
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Comp_StrategicGrenadeStorageWeapon comp = GetWeaponComp(pawn);
            if (comp == null || t == null || t.def != ThingDefOf.Steel)
            {
                return null;
            }

            Job job = JobMaker.MakeJob(MunoDefDataRef.JobDef_ReloadStrategicGrenade, pawn, t);
            job.count = (comp.AmmoCapacity - comp.AmmoCount) * comp.SteelPerGrenade;
            return job;
        }

        //检查小人能否给当前主武器补充榴弹。
        private static bool CanReload(Pawn pawn, bool forced)
        {
            if (pawn == null || pawn.Downed || (!forced && pawn.Drafted)) return false;
            Comp_StrategicGrenadeStorageWeapon comp = GetWeaponComp(pawn);
            return comp != null && !comp.AmmoFull;
        }

        //获取小人当前主武器上的战略榴弹仓组件。
        private static Comp_StrategicGrenadeStorageWeapon GetWeaponComp(Pawn pawn)
        {
            return pawn?.equipment?.Primary?.GetComp<Comp_StrategicGrenadeStorageWeapon>();
        }
    }
}
