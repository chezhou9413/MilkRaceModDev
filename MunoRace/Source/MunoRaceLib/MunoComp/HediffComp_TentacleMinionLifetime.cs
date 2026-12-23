using Verse;

namespace MunoRaceLib.MunoComp
{
    //配置触手个体的限时状态。
    public class HediffCompProperties_TentacleMinionLifetime : HediffCompProperties
    {
        //绑定触手个体的寿命组件。
        public HediffCompProperties_TentacleMinionLifetime()
        {
            compClass = typeof(HediffComp_TentacleMinionLifetime);
        }
    }

    //在限时状态结束时移除触手个体。
    public class HediffComp_TentacleMinionLifetime : HediffComp
    {
        //通过剩余时间区分自然到期和提前移除。
        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();
            bool expired = parent.GetComp<HediffComp_Disappears>().ticksToDisappear <= 0;
            Comp_TentacleMinionController.Vanish(Pawn, expired);
        }
    }
}
