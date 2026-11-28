using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoWorld
{
    //根据和亲公主遭受虐待记录，为缪诺派系提供负向自然好感倾向偏移。
    public class MunoMarriageGoodwillSituationWorker : GoodwillSituationWorker
    {
        //仅在存在和亲公主虐待惩罚时返回 -30 自然好感偏移。
        public override int GetNaturalGoodwillOffset(Faction other)
        {
            if (other?.def != MunoDefDataRef.MunoColony_Faction || Current.Game == null)
            {
                return 0;
            }

            MunoMarriageDiplomacyComponent component = Current.Game.GetComponent<MunoMarriageDiplomacyComponent>();
            if (component == null || !component.NaturalGoodwillPenaltyActive)
            {
                return 0;
            }

            return -30;
        }
    }
}
