#if RW_1_7
using RimWorld;
using RimWorld.QuestGen;
using Verse;
#endif

namespace MunoRaceLib.MunoQuests
{
    //将缪诺受伤突袭队员的庇护邀请接入原版任务生成流程。
    public class QuestNode_MunoProtect : QuestNode_MunoMilitary
    {
        internal const string DefName = "Muno_ProtectRaider";

        //标识保护任务定义。
        protected override string ScriptName => DefName;

#if RW_1_7
        internal const string OpeningOfferKey = "munoOpeningProtection";

        //通过原版任务系统发出一次待接受的邀请，不改变玩家和缪诺的外交关系。
        internal static void OfferAtStart()
        {
            Slate slate = new();
            slate.Set(OpeningOfferKey, true);
            if (!MunoQuestUtility.CanOffer(DefName, slate, out string reason))
            {
                Log.Warning("[MunoRace] 无法发出开局保护突袭队员邀请：" + reason);
                return;
            }

            Map map = MunoQuestUtility.HomeMap(slate);
            slate.Set("map", map);
            slate.Set("points", StorytellerUtility.DefaultThreatPointsNow(map));
            Quest quest = QuestUtility.GenerateQuestAndMakeAvailable(DefDatabase<QuestScriptDef>.GetNamed(DefName), slate);
            if (quest != null) QuestUtility.SendLetterQuestAvailable(quest);
        }
#endif

        //建立尚未启动的保护进度。
        protected override QuestPart_MunoMilitary CreateMission()
        {
            return new QuestPart_MunoProtect
            {
#if RW_1_7
                openingOffer = QuestGen.slate.Get<bool>(OpeningOfferKey)
#endif
            };
        }
    }
}
