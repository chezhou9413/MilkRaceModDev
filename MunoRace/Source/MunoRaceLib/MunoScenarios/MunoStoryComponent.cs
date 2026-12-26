using System.Collections.Generic;
using System.Linq;
#if RW_1_7
using MunoRaceLib.MunoQuests;
#else
using MunoRaceLib.MunoRecording;
#endif
using MunoRaceLib.MunoEndings;
using MunoRaceLib.MunoPursuit;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoScenarios
{
    //记录开局类型，安排保护委托和逃亡追击，定期复核结局资格。
    public class MunoStoryComponent : GameComponent
    {
        public MunoStartMode mode;
        public int startTick = -1;
#if RW_1_7
        private const int ProtectionDeadline = 8 * GenDate.TicksPerDay;
        private int protectionOfferTick;
#endif

        //创建存档专属的剧情状态。
        public MunoStoryComponent(Game game) { }

#if RW_1_7
        //剧本已在 PostGameStart 记录开局类型，普通剧本也会进入这里。
        public override void StartedNewGame()
        {
            if (mode != MunoStartMode.Fugitives)
                protectionOfferTick = Rand.RangeInclusive(5 * GenDate.TicksPerDay, ProtectionDeadline);
        }
#endif

        //初始化开局外交、逃亡者名单及玩法说明。
        public void Begin(MunoStartMode startMode, List<Pawn> starters)
        {
            mode = startMode;
            startTick = Find.TickManager.TicksGame;
            Faction faction = MunoStoryUtility.Faction;
            if (faction == null)
                throw new System.InvalidOperationException("缪诺剧本要求世界中存在缪诺聚落。");
            int goodwill = mode == MunoStartMode.Fugitives ? -100 : mode == MunoStartMode.Expedition ? 80 : 0;
            faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill - faction.GoodwillWith(Faction.OfPlayer),
                canSendMessage: false, canSendHostilityLetter: false);
            if (mode == MunoStartMode.Fugitives)
                Current.Game.GetComponent<MunoPursuitComponent>().Begin(starters);
            string text = mode == MunoStartMode.Expedition
                ? "聚落已为三名开拓者准备物资。建造通讯台后可以联系缪诺聚落。"
                : mode == MunoStartMode.SurvivalShow
                    ? "生存挑战开始。让一名殖民者穿戴摄像机，定期自动拍摄附近殖民者。完整拍完才能积累片段。在杂项菜单放置录像上传站，再让殖民者右键操作上传录像带，即可获得物资，无需通讯台。"
                    : "你们暂时逃离了聚落。追击队将在宽限期后到来；达成和平、原始逃亡者全部离开玩家队伍或完成融入结局，可以解除追击。";
            Find.LetterStack.ReceiveLetter("缪诺开局", text, LetterDefOf.NeutralEvent);
        }

        //按时发送开局邀请，并定期复核结局资格。
        public override void GameComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (now % 250 != 0) return;
#if RW_1_7
            //迁徙或飞行途中没有地面基地时，保留邀请到第八天截止。
            if (protectionOfferTick > 0 && now >= protectionOfferTick
                && (now >= ProtectionDeadline || Find.Maps.Any(MunoQuestUtility.ValidHome)))
            {
                protectionOfferTick = 0;
                QuestNode_MunoProtect.OfferAtStart();
            }
#else
            foreach (Map map in Find.Maps)
            {
                //自动拍摄会再次查询并重建原版复用的殖民者列表，快照用于保持本轮遍历稳定。
                Pawn[] colonists = map.mapPawns.FreeColonistsSpawned.ToArray();
                foreach (Pawn pawn in colonists)
                {
                    if (pawn.apparel == null) continue;
                    foreach (Apparel apparel in pawn.apparel.WornApparel)
                        apparel.GetComp<Comp_MunoCamera>()?.Sample(pawn);
                }
            }
#endif
            Current.Game.GetComponent<MunoEndingComponent>().RefreshEligibility();
        }

        //保存开局类型、剧情起点和邀请时间，读档后不重新抽取。
        public override void ExposeData()
        {
            Scribe_Values.Look(ref mode, "mode");
            Scribe_Values.Look(ref startTick, "startTick", -1);
#if RW_1_7
            Scribe_Values.Look(ref protectionOfferTick, "protectionOfferTick");
#endif
        }
    }
}
