using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld
{
    //显示缪诺通讯首页、和亲事务和后勤料理试吃页面。
    [StaticConstructorOnStartup]
    public partial class Dialog_MunoMarriageComms : MunoWindowBase
    {
        private readonly Pawn negotiator;
        private CommPage currentPage;
        private string replyText;
        private string currentPortraitTexPath;
        private bool logisticsCuisineReplied;
        private MunoLogisticsCuisineState logisticsCuisineState;
        private MunoTypewriterTextState typewriter = new MunoTypewriterTextState();

        //和亲通讯当前所在的页面。
        private enum CommPage
        {
            Greeting,
            MarriageManager,
            LogisticsCuisine,
            Reply
        }

        //打开谈判者的聚落通讯首页。
        public Dialog_MunoMarriageComms(Pawn negotiator)
        {
            this.negotiator = negotiator;
            doWindowBackground = false;
            SetPage(CommPage.Greeting, MunoCommDialogueUtility.RandomGreetingLine());
        }

        //首页直接办理所选事务，问候文字不拦截第一次点击。
        private void HandleGreetingAction(MunoCommMainMenuAction action)
        {
            if (action == MunoCommMainMenuAction.None) return;
            typewriter.Complete();
            if (action == MunoCommMainMenuAction.OpenPopulationExchange)
            {
                MunoCommServiceMenu.OpenMilitary(negotiator);
                return;
            }

            if (action == MunoCommMainMenuAction.OpenExchange)
            {
                if (!MunoCommServiceMenu.CanUsePeacefulServices()) return;
                SetPage(CommPage.MarriageManager, MunoCommDialogueUtility.RandomManagerPromptLine());
                return;
            }

            if (action == MunoCommMainMenuAction.ForceRefreshMarriage)
            {
                MunoMarriageRequestUtility.DebugForceRefreshRequest(MunoMarriageDiplomacyService.Component());
                replyText = null;
                SetPage(CommPage.MarriageManager, MunoCommDialogueUtility.RandomManagerPromptLine());
                return;
            }

            if (action == MunoCommMainMenuAction.OpenLogistics)
            {
                MunoCommServiceMenu.OpenLogistics(negotiator, () =>
                {
                    logisticsCuisineReplied = false;
                    logisticsCuisineState = MunoLogisticsCuisineComponent.Current()?.State ?? MunoLogisticsCuisineState.Available;
                    SetPage(CommPage.LogisticsCuisine, MunoLogisticsCuisinePageView.DialogueForState(logisticsCuisineState));
                });
                return;
            }

            if (action == MunoCommMainMenuAction.RequestIntegration)
            {
                MunoEndings.MunoEndingService.Open(negotiator);
                return;
            }

            if (action == MunoCommMainMenuAction.Close)
            {
                Close();
            }
        }

        //绘制后勤管理员料理试吃页面。
        private void DrawLogisticsCuisinePage(Rect rect)
        {
            MunoLogisticsCuisineComponent component = MunoLogisticsCuisineComponent.Current();
            if (!logisticsCuisineReplied && component != null)
            {
                logisticsCuisineState = component.State;
            }

            var action = DrawCuisineChoices(rect);
            if (action == MunoLogisticsCuisinePageView.PageAction.None)
            {
                return;
            }

            if (CompleteTextIfNeeded())
            {
                return;
            }

            if (action == MunoLogisticsCuisinePageView.PageAction.RequestCuisine)
            {
                logisticsCuisineReplied = true;
                string replyText = "后勤管理员暂时无法送达分子料理。";
                if (component != null)
                {
                    component.TryRequestCuisine(negotiator, out replyText);
                }

                logisticsCuisineState = component?.State ?? logisticsCuisineState;
                SetPage(CommPage.LogisticsCuisine, replyText);
                return;
            }

            if (action == MunoLogisticsCuisinePageView.PageAction.RefuseCuisine)
            {
                logisticsCuisineReplied = true;
                SetPage(CommPage.LogisticsCuisine, MunoLogisticsCuisineText.RejectReplyText);
                return;
            }

            if (action == MunoLogisticsCuisinePageView.PageAction.FeedbackDelicious)
            {
                ApplyLogisticsFeedback(component, MunoLogisticsCuisineFeedback.Delicious);
                return;
            }

            if (action == MunoLogisticsCuisinePageView.PageAction.FeedbackOrdinary)
            {
                ApplyLogisticsFeedback(component, MunoLogisticsCuisineFeedback.Ordinary);
                return;
            }

            if (action == MunoLogisticsCuisinePageView.PageAction.FeedbackAwful)
            {
                ApplyLogisticsFeedback(component, MunoLogisticsCuisineFeedback.Awful);
                return;
            }

            Close();
        }

        //应用玩家对后勤分子料理的反馈并显示管理员回复。
        private void ApplyLogisticsFeedback(MunoLogisticsCuisineComponent component, MunoLogisticsCuisineFeedback feedback)
        {
            logisticsCuisineReplied = true;
            string replyText = component?.ApplyFeedback(feedback, negotiator) ?? MunoLogisticsCuisineText.AwaitingTasteText;
            logisticsCuisineState = component?.State ?? logisticsCuisineState;
            SetPage(CommPage.LogisticsCuisine, replyText);
        }

        //有和亲请求时显示候选人，否则显示管理员回复。
        private void DrawMarriageManagerPage(Rect rect)
        {
            if (!MunoMarriageDiplomacyService.TryGetOrCreateCandidates(out List<MunoMarriageCandidateRecord> candidates, out string failReason))
            {
                if (replyText == null)
                {
                    MunoCommDialogueResult noRequestReply = MunoCommDialogueUtility.RandomNoRequestReplyLine();
                    replyText = string.IsNullOrEmpty(failReason) ? noRequestReply.text : failReason;
                    currentPortraitTexPath = string.IsNullOrEmpty(failReason) ? noRequestReply.portraitTexPath : null;
                    typewriter.SetText(replyText);
                }

                DrawReplyPage(rect);
                return;
            }

            DrawCandidates(rect, candidates);
        }
        //尝试接受指定候选并进入回复页面。
        private void AcceptCandidate(Pawn pawn)
        {
            if (MunoMarriageDiplomacyService.TryAcceptPrincess(negotiator, pawn, out string failReason))
            {
                MunoCommDialogueResult acceptReply = MunoCommDialogueUtility.RandomAcceptReplyLine();
                replyText = acceptReply.text;
                SetPage(CommPage.Reply, acceptReply);
                return;
            }

            replyText = failReason ?? "本次和亲安排出现问题。";
            SetPage(CommPage.Reply, replyText);
        }

        //拒绝本次请求后显示管理员的回复。
        private void RejectMarriage()
        {
            MunoMarriageDiplomacyService.RejectCurrentRequest();
            MunoCommDialogueResult rejectReply = MunoCommDialogueUtility.RandomRejectReplyLine();
            replyText = rejectReply.text;
            SetPage(CommPage.Reply, rejectReply);
        }

        //切换纯文本页面，料理试吃和反馈回复沿用后勤管理员立绘。
        private void SetPage(CommPage page, string dialogueText)
        {
            currentPage = page;
            currentPortraitTexPath = page == CommPage.LogisticsCuisine ? MunoCommServiceMenu.LogisticsPortraitPath : null;
            typewriter.SetText(dialogueText);
        }

        //切换通讯页面并应用对白自带的立绘。
        private void SetPage(CommPage page, MunoCommDialogueResult dialogue)
        {
            currentPage = page;
            currentPortraitTexPath = dialogue?.portraitTexPath;
            typewriter.SetText(dialogue?.text ?? string.Empty);
        }

        //在文本尚未完整显示时立即展开全文，并拦截本次操作。
        private bool CompleteTextIfNeeded()
        {
            if (typewriter.Completed)
            {
                return false;
            }

            typewriter.Complete();
            return true;
        }
    }
}
