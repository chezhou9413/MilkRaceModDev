using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld
{
    //负责管理缪诺人口交换通讯窗口的页面、上下文和提交动作。
    [StaticConstructorOnStartup]
    public partial class Dialog_MunoHostageExchange : MunoWindowBase
    {
        private readonly Pawn negotiator;
        private readonly Map map;
        private readonly Settlement settlement;
        private readonly Caravan caravan;
        private readonly bool caravanMode;
        private MunoHostageExchangeDraft draft = new MunoHostageExchangeDraft();
        private CommPage currentPage;
        private Vector2 targetScrollPosition;
        private Vector2 rewardScrollPosition;
        private Vector2 previewScrollPosition;
        private MunoTypewriterTextState typewriter = new MunoTypewriterTextState();

        //表示通讯窗口当前显示的交换页面。
        private enum CommPage
        {
            MainMenu,
            Targets,
            Rewards
        }

        //构建绑定当前地图谈判者的人口交换窗口。
        public Dialog_MunoHostageExchange(Pawn negotiator)
        {
            this.negotiator = negotiator;
            map = negotiator?.Map;
            doWindowBackground = false;
            typewriter.SetText(MunoCommDialogueUtility.RandomGreeting());
        }

        //构建人口交换窗口，并按需要直接进入候选选择页。
        public Dialog_MunoHostageExchange(Pawn negotiator, bool startAtExchange) : this(negotiator)
        {
            if (startAtExchange)
            {
                SetPage(CommPage.Targets);
            }
        }

        //构建绑定缪诺据点远行队的批量交换窗口，直接进入目标选择页。
        public Dialog_MunoHostageExchange(Settlement settlement, Caravan caravan)
        {
            this.settlement = settlement;
            this.caravan = caravan;
            caravanMode = true;
            List<Pawn> pawns = caravan?.PawnsListForReading;
            negotiator = pawns != null && pawns.Count > 0 ? pawns[0] : null;
            doWindowBackground = false;
            SetPage(CommPage.Targets);
        }

        //在窗口通过外部关闭方式结束时清理尚未提交的物资预览。
        public override void PreClose()
        {
            draft?.DisposePreview();
            base.PreClose();
        }

        //返回当前上下文内的可交换候选列表。
        private List<Pawn> GetCandidates()
        {
            return caravanMode ? MunoHostageExchangeService.GetExchangeCandidates(caravan) : MunoHostageExchangeService.GetExchangeCandidates(map);
        }

        //判断纯物资奖励是否会导致据点交换后远行队没有可用载体。
        private bool CannotCarryItemRewardsAfterExchange()
        {
            if (draft.CountRewardType(MunoExchangeRewardType.RandomItems) == 0
                || draft.CountRewardType(MunoExchangeRewardType.MunoPawn) > 0
                || caravan == null)
            {
                return false;
            }

            List<Pawn> caravanPawns = caravan.PawnsListForReading;
            for (int i = 0; i < caravanPawns.Count; i++)
            {
                if (!draft.IsSelected(caravanPawns[i]))
                {
                    return false;
                }
            }

            return true;
        }

        //提交当前人员和奖励分配到据点或穿梭机服务。
        private void TrySubmitExchange()
        {
            if (!draft.EnsureItemPreview(out string previewFailReason))
            {
                Messages.Message(previewFailReason ?? "未能生成随机物资奖励。", MessageTypeDefOf.RejectInput, false);
                return;
            }

            List<MunoExchangeTargetRecord> targets = draft.BuildTargetRecords();
            if (caravanMode)
            {
                if (MunoHostageExchangeService.TryExchangePawns(settlement, caravan, targets, draft.ItemRewards, out string failReason, out List<Pawn> joinedPawns))
                {
                    Messages.Message("已完成 " + targets.Count + " 名人员的缪诺批量交换，加入 " + joinedPawns.Count + " 名缪诺成员。", MessageTypeDefOf.PositiveEvent, false);
                    draft = new MunoHostageExchangeDraft();
                    Close();
                }
                else
                {
                    Messages.Message(failReason ?? "未能完成缪诺批量交换。", MessageTypeDefOf.RejectInput, false);
                    draft.DisposePreview();
                }

                return;
            }

            if (MunoShuttleExchangeService.TryStartExchange(negotiator, targets, draft.ItemRewards, out string shuttleFailReason))
            {
                Messages.Message("缪诺接收穿梭机已进场，请将选中的 " + targets.Count + " 名目标送入穿梭机。", MessageTypeDefOf.TaskCompletion, false);
                draft = new MunoHostageExchangeDraft();
                Close();
            }
            else
            {
                Messages.Message(shuttleFailReason ?? "未能发起缪诺接收流程。", MessageTypeDefOf.RejectInput, false);
                draft.DisposePreview();
            }
        }

        //组合当前地图穿梭机交换状态文本。
        private static string BuildStatusText()
        {
            MunoShuttleExchangeSession session = MunoShuttleExchangeService.CurrentSession();
            if (!session.HasActiveSession)
            {
                return "当前没有进行中的缪诺接收流程。";
            }

            return "进行中：已装载 " + session.LoadedTargetCount + " / " + session.TargetCount + " 名目标。";
        }

        //切换人员选择和奖励设置页面。
        private void SetPage(CommPage page)
        {
            currentPage = page;
        }
    }
}
