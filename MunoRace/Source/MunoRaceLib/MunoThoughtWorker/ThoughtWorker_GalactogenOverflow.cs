using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoGenes;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoThoughtWorker
{
    //根据具备乳源质能力者的储量溢出阶段触发对应涨奶心情状态。
    public class ThoughtWorker_GalactogenOverflow : ThoughtWorker
    {
        //检查角色是否具备乳源质能力以及当前是否超出安全容量。
        protected override ThoughtState CurrentStateInternal(Pawn p)
        {
            if (!GalactogenCapabilityUtility.HasGalactogen(p))
            {
                return ThoughtState.Inactive;
            }
            var comp = p.TryGetComp<ThingComp_Galactogen>();
            if (comp == null || comp.MaxGalactogen <= 0)
            {
                return ThoughtState.Inactive;
            }
            float percentage = comp.CurrentGalactogen / comp.MaxGalactogen;
            if (percentage >= 1.2f)
            {
                return ThoughtState.ActiveAtStage(1);
            }
            if (percentage > 1.0f)
            {
                return ThoughtState.ActiveAtStage(0);
            }
            return ThoughtState.Inactive;
        }
    }
}
