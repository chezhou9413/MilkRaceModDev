using Verse;

namespace MunoRaceLib.MunoComp
{
    //定义近战电击抓捕武器每次命中累加的麻痹量、体型上限与满麻痹持续时间。
    public class CompProperties_MunoShockMelee : CompProperties
    {
        public float paralysisPerHit = 0.2f;
        public float maxTargetBodySize = 1.5f;
        public int fullParalysisTicks = 15000;

        //绑定对应的空运行组件类型以便武器 Def 携带配置数据。
        public CompProperties_MunoShockMelee()
        {
            compClass = typeof(Comp_MunoShockMelee);
        }
    }

    //挂载在电击近战武器上的标记组件，配置由伤害后置补丁读取。
    public class Comp_MunoShockMelee : ThingComp
    {
    }
}
