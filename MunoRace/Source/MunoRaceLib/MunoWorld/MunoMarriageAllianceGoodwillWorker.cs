using MunoRaceLib.MunoDefRef;
using RimWorld;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld
{
    //根据接受缪诺和亲的次数，为缪诺派系提供正向自然好感倾向偏移。
    public class MunoMarriageAllianceGoodwillWorker : GoodwillSituationWorker
    {
        //每次接受和亲提供 +20 自然好感倾向（最多叠加两次共 +40）。
        public override int GetNaturalGoodwillOffset(Faction other)
        {
            if (other?.def != MunoDefDataRef.MunoColony_Faction || Current.Game == null)
            {
                return 0;
            }

            MunoMarriageDiplomacyComponent component = Current.Game.GetComponent<MunoMarriageDiplomacyComponent>();
            if (component == null)
            {
                return 0;
            }

            int count = Mathf.Min(component.AcceptedRequestCount, 2);
            if (count > 0)
            {
                return 20 * count;
            }

            return component.NaturalGoodwillRewardActive ? 20 : 0;
        }
    }
}
