using System.Collections.Generic;
using MunoRaceLib.MunoScenarios;
using RimWorld;
using UnityEngine;
using Verse;
using CuisineAction = MunoRaceLib.MunoWorld.MunoLogisticsCuisinePageView.PageAction;

namespace MunoRaceLib.MunoWorld;

//聚落、后勤和和亲通讯页共用终端外框。
public partial class Dialog_MunoMarriageComms
{
    private readonly MunoCommFrame frame = new();
    private readonly MunoCommChoices<MunoCommMainMenuAction> menu = new();
    private readonly MunoCommChoices<CuisineAction> cuisine = new();
    private Vector2 candidateScroll;

    public override Vector2 InitialSize => MunoCommFrame.Size;
    protected override float Margin => 0f;

    //立绘和身份固定在左侧，回复与选项在右侧滚动。
    public override void DoWindowContents(Rect inRect)
    {
        bool home = currentPage == CommPage.Greeting;
        bool logistics = currentPage == CommPage.LogisticsCuisine;
        string name = home ? "聚落管理员" : logistics ? "后勤管理员" : "和亲管理员";
        MunoCommPortraitLayout portrait = home || logistics
            ? MunoCommUIConfigUtility.HomePortrait() : MunoCommUIConfigUtility.MarriagePortrait();
        if (frame.Draw(inRect, "缪诺通讯终端", name, portrait, currentPortraitTexPath, !home))
        {
            Close();
            return;
        }
        if (frame.Back)
        {
            replyText = null;
            logisticsCuisineReplied = false;
            candidateScroll = Vector2.zero;
            SetPage(CommPage.Greeting, MunoCommDialogueUtility.RandomGreetingLine());
            return;
        }

        Rect disconnect = frame.Footer;
        disconnect.x -= 10f;
        disconnect.width = Mathf.Min(176f, disconnect.width * 0.5f);
        if (MunoCommFrame.Button(disconnect, "断开通讯"))
        {
            if (home || !CompleteTextIfNeeded()) Close();
            return;
        }

        switch (currentPage)
        {
            case CommPage.Greeting:
                DrawGreetingPage(frame.Content);
                break;
            case CommPage.LogisticsCuisine:
                DrawLogisticsCuisinePage(frame.Content);
                break;
            case CommPage.MarriageManager:
                DrawMarriageManagerPage(frame.Content);
                break;
            case CommPage.Reply:
                DrawReplyPage(frame.Content);
                break;
        }
    }

    //管理员入口紧随问候语，融入申请和开发者选项仍按原条件显示。
    private void DrawGreetingPage(Rect rect)
    {
        menu.Add(MunoCommMainMenuAction.OpenPopulationExchange, "军事管理员");
        menu.Add(MunoCommMainMenuAction.OpenLogistics, "后勤管理员");
        menu.Add(MunoCommMainMenuAction.OpenExchange, "和亲事项管理人");
        if (Current.Game.GetComponent<MunoStoryComponent>().mode != MunoStartMode.None)
            menu.Add(MunoCommMainMenuAction.RequestIntegration, "申请融入缪诺聚落");
        if (DebugSettings.godMode)
            menu.Add(MunoCommMainMenuAction.ForceRefreshMarriage, "立刻刷新和亲");
        HandleGreetingAction(menu.Draw(rect, typewriter.FullText, typewriter));
    }

    //按试吃进度列出邀请或反馈选项，回复阶段仅显示正文。
    private CuisineAction DrawCuisineChoices(Rect rect)
    {
        if (!logisticsCuisineReplied && logisticsCuisineState == MunoLogisticsCuisineState.Available)
        {
            cuisine.Add(CuisineAction.RequestCuisine, "好啊");
            cuisine.Add(CuisineAction.RefuseCuisine, "不需要");
        }
        else if (!logisticsCuisineReplied && logisticsCuisineState == MunoLogisticsCuisineState.PendingFeedback)
        {
            cuisine.Add(CuisineAction.FeedbackDelicious, "这料理非常美味");
            cuisine.Add(CuisineAction.FeedbackOrdinary, "平平无奇，没什么特别的");
            cuisine.Add(CuisineAction.FeedbackAwful, "是不是变质了？好难吃...");
        }
        return cuisine.Draw(rect, typewriter.FullText, typewriter);
    }

    //和亲回复沿用相同的对白框。
    private void DrawReplyPage(Rect rect)
    {
        menu.Draw(rect, typewriter.FullText, typewriter);
    }

    //在较小窗口中让候选卡片和提示语一起滚动，底部操作始终可见。
    private void DrawCandidates(Rect rect, List<MunoMarriageCandidateRecord> candidates)
    {
        GameFont font = Text.Font;
        bool wrap = Text.WordWrap;
        float width = rect.width - 18f;
        float promptHeight;
        try
        {
            Text.Font = GameFont.Medium;
            Text.WordWrap = true;
            promptHeight = Mathf.Ceil(Text.CalcHeight(typewriter.FullText, width - 32f)) + 36f;
        }
        finally
        {
            Text.Font = font;
            Text.WordWrap = wrap;
        }

        float cardY = promptHeight + 16f;
        float cardHeight = Mathf.Clamp(rect.height - cardY - 4f, 200f, 330f);
        Rect view = new(0f, 0f, width, Mathf.Max(rect.height, cardY + cardHeight + 4f));
        Widgets.BeginScrollView(rect, ref candidateScroll, view);
        try
        {
            DrawReplyPage(new Rect(0f, 0f, width, promptHeight));
            float cardWidth = (width - 28f) / 3f;
            for (int i = 0; i < candidates.Count && i < 3; i++)
            {
                Rect card = new(2f + i * (cardWidth + 12f), cardY, cardWidth, cardHeight);
                DrawCandidateCard(card, candidates[i].pawn, i + 1);
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }

        Rect reject = frame.Footer;
        reject.xMin += reject.width * 0.5f;
        if (MunoCommFrame.Button(reject, "拒绝和亲", centered: true) && !CompleteTextIfNeeded())
            RejectMarriage();
    }

    //卡片悬停时只调整底色和边框，头像缓存尺寸保持不变。
    private void DrawCandidateCard(Rect rect, Pawn pawn, int index)
    {
        bool hovered = Mouse.IsOver(rect);
        Widgets.DrawBoxSolidWithOutline(rect, new Color(0.12f, 0.13f, 0.16f, hovered ? 0.75f : 0.4f),
            hovered ? Color.white : MunoCommFrame.Cyan, hovered ? 3 : 2);
        Rect inner = rect.ContractedBy(10f);
        float height = Text.LineHeightOf(GameFont.Small) * 2f + 8f;
        Rect label = new(inner.x, inner.yMax - height, inner.width, height);
        Rect image = new(inner.x, inner.y, inner.width, label.y - inner.y - 6f);
        RenderTexture portrait = PortraitsCache.Get(pawn, image.size, Rot4.South, new Vector3(0f, 0f, 0.15f), 1.15f);
        GUI.DrawTexture(image, portrait, ScaleMode.ScaleToFit, alphaBlend: true);
        MunoCommFrame.Label(label, $"{index}  {pawn.LabelShortCap}", TextAnchor.MiddleCenter, Color.white, GameFont.Small);
        if (Widgets.ButtonInvisible(rect) && !CompleteTextIfNeeded()) AcceptCandidate(pawn);
    }
}
