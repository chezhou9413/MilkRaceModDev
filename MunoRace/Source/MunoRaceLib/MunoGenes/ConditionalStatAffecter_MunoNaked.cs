using RimWorld;
using Verse;

namespace MunoRaceLib.MunoGenes
{
    //在角色处于裸体状态时生效的条件属性修正器，用于缪诺体质的裸体魅力加成。
    public class ConditionalStatAffecter_MunoNaked : ConditionalStatAffecter
    {
        //属性面板中显示的生效条件名称。
        public override string Label => "裸体";

        //判断请求对象是否为当前处于裸体状态的小人。
        public override bool Applies(StatRequest req)
        {
            return req.Thing is Pawn pawn
                && pawn.apparel != null
                && pawn.apparel.PsychologicallyNude;
        }
    }
}
