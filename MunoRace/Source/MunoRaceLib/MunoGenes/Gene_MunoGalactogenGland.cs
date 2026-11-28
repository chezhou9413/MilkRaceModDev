using MunoRaceLib.MunoComp;
using Verse;

namespace MunoRaceLib.MunoGenes
{
    //在乳源质腺体基因生效或移除时同步基础储腺状态并刷新乳源质上限。
    public class Gene_MunoGalactogenGland : Gene
    {
        //获得基因后添加基础储腺状态并刷新容量上限。
        public override void PostAdd()
        {
            base.PostAdd();
            GalactogenCapabilityUtility.SyncBaseGlandHediff(pawn);
            pawn?.GetComp<ThingComp_Galactogen>()?.RefreshLimits();
        }

        //失去基因后按实际能力移除储腺状态。
        public override void PostRemove()
        {
            base.PostRemove();
            GalactogenCapabilityUtility.SyncBaseGlandHediff(pawn);
        }
    }
}
