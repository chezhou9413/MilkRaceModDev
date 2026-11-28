using Verse;

namespace MunoRaceLib.MunoGenes
{
    //为跨种族携带缪诺特征基因的角色绘制牛角，并避免在纯种缪诺上与 HAR 附加部件重复渲染。
    public class PawnRenderNodeWorker_MunoGeneHorns : PawnRenderNodeWorker_FlipWhenCrawling
    {
        //仅对非纯种缪诺角色启用基因牛角节点。
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (GalactogenCapabilityUtility.IsPureMunoRace(parms.pawn))
            {
                return false;
            }

            return base.CanDrawNow(node, parms);
        }
    }
}
