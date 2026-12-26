using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld;

//通讯台和远行队共用军事管理员的人员选择与奖励设置页。
public partial class Dialog_MunoHostageExchange
{
    private readonly MunoCommFrame frame = new();
    private readonly MunoCommChoices<MunoCommMainMenuAction> menu = new();

    public override Vector2 InitialSize => MunoCommFrame.Size;
    protected override float Margin => 0f;

    //沿用通讯终端的标题栏、立绘和背景，列表向上下扩展并留出固定操作栏。
    public override void DoWindowContents(Rect inRect)
    {
        bool greeting = currentPage == CommPage.MainMenu;
        bool rewards = currentPage == CommPage.Rewards;
        if (frame.Draw(inRect, "缪诺通讯终端", greeting ? "聚落管理员" : "军事管理员",
            MunoCommUIConfigUtility.HomePortrait(), greeting ? null : MunoCommServiceMenu.MilitaryPortraitPath, rewards))
        {
            Close();
            return;
        }
        if (frame.Back)
        {
            SetPage(CommPage.Targets);
            return;
        }
        if (greeting)
        {
            DrawExchangeGreeting();
            return;
        }

        List<Pawn> candidates = GetCandidates();
        draft.SyncCandidates(candidates);
        Rect panel = frame.Content;
        panel.yMin = inRect.y + 98f;
        panel.xMax = inRect.xMax - 38f;
        Rect footer = new(panel.x, inRect.yMax - frame.Footer.height - 30f, panel.width, frame.Footer.height);
        panel.yMax = footer.y - 12f;
        MunoCommUIStyle.DrawBorder(panel, MunoCommFrame.Cyan, 4);

        GameFont font = Text.Font;
        TextAnchor anchor = Text.Anchor;
        bool wrap = Text.WordWrap;
        Color color = GUI.color;
        try
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = Color.white;
            Rect body = panel.ContractedBy(16f);
            DrawHeader(ref body, candidates, rewards);
            if (rewards) DrawRewards(body, footer);
            else DrawTargets(body, footer, candidates);
        }
        finally
        {
            Text.Font = font;
            Text.Anchor = anchor;
            Text.WordWrap = wrap;
            GUI.color = color;
        }
    }

    //从单独的交换窗口进入时仍可展开问候文本或结束通讯。
    private void DrawExchangeGreeting()
    {
        menu.Add(MunoCommMainMenuAction.OpenPopulationExchange, "军事管理员");
        MunoCommMainMenuAction action = menu.Draw(frame.Content, typewriter.FullText, typewriter);
        Rect disconnect = frame.Footer;
        disconnect.width = Mathf.Min(176f, disconnect.width);
        if (MunoCommFrame.Button(disconnect, "断开通讯")) action = MunoCommMainMenuAction.Close;
        if (action == MunoCommMainMenuAction.None) return;
        if (!typewriter.Completed) typewriter.Complete();
        else if (action == MunoCommMainMenuAction.Close) Close();
        else SetPage(CommPage.Targets);
    }

    //将批量操作和页面标题放在同一行，列表滚动时始终可见。
    private void DrawHeader(ref Rect area, List<Pawn> candidates, bool rewards)
    {
        string title = rewards ? "奖励设置" : caravanMode ? "据点批量交换" : "穿梭机批量接收";
        float height = Mathf.Max(Text.LineHeightOf(GameFont.Medium) + 10f, Text.LineHeight + 14f);
        float width = Mathf.Ceil(Text.CalcSize(rewards ? "全部缪诺" : "全选").x) + 32f;
        Rect right = new(area.xMax - width, area.y, width, height);
        Rect left = new(right.x - width - 6f, area.y, width, height);
        MunoCommFrame.Label(new Rect(area.x, area.y, left.x - area.x - 4f, height), title,
            TextAnchor.MiddleLeft, Color.white, singleLine: true);
        if (MunoCommFrame.Button(left, rewards ? "全部缪诺" : "全选", candidates.Count > 0, true, GameFont.Small))
        {
            if (rewards) draft.SetAllRewardTypes(MunoExchangeRewardType.MunoPawn);
            else draft.SelectAll(candidates);
        }
        if (MunoCommFrame.Button(right, rewards ? "全部物资" : "清空", draft.SelectedCount > 0, true, GameFont.Small))
        {
            if (rewards) draft.SetAllRewardTypes(MunoExchangeRewardType.RandomItems);
            else draft.ClearSelection();
        }
        area.yMin += height + 8f;
    }

    //显示可选范围和接收状态，人数随整行选择即时更新。
    private void DrawTargets(Rect area, Rect footer, List<Pawn> candidates)
    {
        string status = caravanMode ? "确认后立即在据点完成交换。" : BuildStatusText();
        string rules = "可选成年殖民者、囚犯和奴隶。每人可换一名缪诺成员或等值物资。\n" + status;
        float height = Mathf.Ceil(Text.CalcHeight(rules, area.width)) + 6f;
        Widgets.Label(new Rect(area.x, area.y, area.width, height), rules);
        area.yMin += height + 8f;
        DrawPawns(area, candidates, ref targetScrollPosition, false);

        Rect next = new(footer.center.x, footer.y, footer.width * 0.5f, footer.height);
        footer.xMax = next.x;
        MunoCommFrame.Label(footer, $"已选 {draft.SelectedCount} / {candidates.Count}", TextAnchor.MiddleLeft, Color.white);
        if (MunoCommFrame.Button(next, "进入奖励设置", draft.SelectedCount > 0, true))
        {
            rewardScrollPosition = previewScrollPosition = Vector2.zero;
            SetPage(CommPage.Rewards);
        }
        if (draft.SelectedCount == 0) TooltipHandler.TipRegion(next, "请先选择至少一名人员。");
    }

    //分配和物资预览分别滚动，提交前按当前人员、奖励及运载条件判断。
    private void DrawRewards(Rect area, Rect footer)
    {
        Rect summary = area;
        summary.yMin = area.yMax - Mathf.Min(area.height * 0.40f, Text.LineHeight * 6f + 24f);
        area.yMax = summary.y - 10f;
        DrawPawns(area, draft.SelectedPawns, ref rewardScrollPosition, true);
        int items = draft.CountRewardType(MunoExchangeRewardType.RandomItems);
        string reason = null;
        if (items > 0) draft.EnsureItemPreview(out reason);
        DrawPreview(summary, items, reason);

        if (draft.SelectedCount == 0) reason = "请返回选择至少一名人员。";
        else if (!caravanMode && MunoShuttleExchangeService.CurrentSession().HasActiveSession)
            reason = "已有缪诺接收穿梭机正在执行任务。";
        else if (caravanMode && CannotCarryItemRewardsAfterExchange())
            reason = "请保留一名远行队成员，或将至少一份奖励设为缪诺成员，以便携带物资。";

        Rect submit = new(footer.center.x, footer.y, footer.width * 0.5f, footer.height);
        footer.xMax = submit.x - 8f;
        if (MunoCommFrame.Button(footer, "返回人员选择")) SetPage(CommPage.Targets);
        if (MunoCommFrame.Button(submit, caravanMode ? "确认批量交换" : "请求接收穿梭机", reason.NullOrEmpty(), true))
            TrySubmitExchange();
        if (!reason.NullOrEmpty()) TooltipHandler.TipRegion(submit, reason);
    }

    //物资清单使用草稿中已锁定的物品，长清单可单独滚动查看。
    private void DrawPreview(Rect area, int items, string error)
    {
        Widgets.DrawLineHorizontal(area.x, area.y, area.width, MunoCommFrame.Cyan);
        area.yMin += 10f;
        string delivery = caravanMode ? "直接加入远行队" : "穿梭机离场后空投";
        var text = new StringBuilder($"奖励预览    缪诺成员 {draft.SelectedCount - items} 名    等值物资 {items} 份");
        if (!error.NullOrEmpty()) text.AppendLine().Append(error);
        else if (items > 0)
        {
            text.AppendLine().Append($"物资基准 {draft.ItemPawnValue.ToStringMoney()}    实际价值 {draft.ItemRewardMarketValue.ToStringMoney()}    {delivery}");
            foreach (Thing item in draft.ItemRewards)
                text.AppendLine().Append($"{item.LabelCap}    {(item.MarketValue * item.stackCount).ToStringMoney()}");
        }
        Widgets.LabelScrollable(area, text.ToString(), ref previewScrollPosition, takeScrollbarSpaceEvenIfNoScrollbar: false);
    }

    //按图标和双行文字计算行高，候选与奖励使用相同的列表间距。
    private void DrawPawns(Rect area, List<Pawn> pawns, ref Vector2 scroll, bool rewards)
    {
        if (pawns.Count == 0)
        {
            MunoCommFrame.Label(area, rewards ? "所选人员已不可用，请返回重新选择。" : "当前没有符合条件的人员。",
                TextAnchor.MiddleCenter, Color.white, GameFont.Small);
            return;
        }

        float rowHeight = Mathf.Max(44f, (Text.LineHeight + 3f) * 2f) + 14f;
        float height = pawns.Count * (rowHeight + 4f) - 4f;
        Rect view = new(0f, 0f, area.width - (height > area.height ? 18f : 0f), Mathf.Max(area.height, height));
        Widgets.BeginScrollView(area, ref scroll, view);
        try
        {
            for (int i = 0; i < pawns.Count; i++)
            {
                Rect row = new(0f, i * (rowHeight + 4f), view.width, rowHeight);
                if (row.yMax < scroll.y || row.y > scroll.y + area.height) continue;
                DrawPawnRow(row, pawns[i], rewards);
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    //整行点击切换人员，勾号区分已选和悬停，长名称可用提示查看。
    private void DrawPawnRow(Rect row, Pawn pawn, bool rewards)
    {
        bool selected = !rewards && draft.IsSelected(pawn);
        bool highlighted = !rewards && (selected || Mouse.IsOver(row));
        if (highlighted) Widgets.DrawBoxSolid(row, Color.white);
        Color ink = highlighted ? Color.black : Color.white;
        Rect inner = row.ContractedBy(8f, 6f);
        if (!rewards)
        {
            Rect box = new(inner.x + 2f, inner.center.y - 9f, 18f, 18f);
            MunoCommUIStyle.DrawBorder(box, ink, 2);
            if (selected)
            {
                Vector2 joint = new(box.x + 8f, box.y + 13f);
                Widgets.DrawLine(new Vector2(box.x + 4f, box.y + 9f), joint, ink, 2f);
                Widgets.DrawLine(joint, new Vector2(box.x + 14f, box.y + 5f), ink, 2f);
            }
            inner.xMin += 30f;
            if (Widgets.ButtonInvisible(row)) draft.SetSelected(pawn, !selected);
        }
        else
        {
            DrawRewardChoice(ref inner, pawn);
        }

        Rect icon = new(inner.x, inner.center.y - 22f, 44f, 44f);
        Widgets.ThingIcon(icon, pawn);
        inner.xMin = icon.xMax + 10f;
        Rect label = new(inner.x, inner.y, inner.width, inner.height * 0.5f);
        MunoCommFrame.Label(label, pawn.LabelCap, TextAnchor.MiddleLeft, ink, GameFont.Small, highlighted, singleLine: true);
        string detail = "价值 " + pawn.MarketValue.ToStringMoney();
        if (!rewards)
            detail = $"{MunoHostageExchangeService.GetPawnRoleLabel(pawn)}    {pawn.ageTracker.AgeBiologicalYears} 岁    {MunoHostageExchangeService.GetPawnStatusLabel(pawn)}    {detail}";
        label.y += label.height;
        MunoCommFrame.Label(label, detail, TextAnchor.MiddleLeft, ink, GameFont.Small, singleLine: true);
    }

    //直接列出两种奖励，白底标明当前分配。
    private void DrawRewardChoice(ref Rect inner, Pawn pawn)
    {
        bool member = draft.GetRewardType(pawn) == MunoExchangeRewardType.MunoPawn;
        float width = Mathf.Ceil(Text.CalcSize("缪诺成员").x) + 30f;
        Rect right = new(inner.xMax - width, inner.y, width, inner.height);
        Rect left = new(right.x - width - 4f, right.y, width, right.height);
        inner.xMax = left.x - 8f;
        if (MunoCommFrame.Button(left, "缪诺成员", centered: true, font: GameFont.Small, selected: member))
            draft.SetRewardType(pawn, MunoExchangeRewardType.MunoPawn);
        if (MunoCommFrame.Button(right, "等值物资", centered: true, font: GameFont.Small, selected: !member))
            draft.SetRewardType(pawn, MunoExchangeRewardType.RandomItems);
    }
}
