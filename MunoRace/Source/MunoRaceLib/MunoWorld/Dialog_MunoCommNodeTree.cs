using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld
{
    //用缪诺通讯样式显示服务对话，沿用原版节点的跳转和执行逻辑。
    [StaticConstructorOnStartup]
    public class Dialog_MunoCommNodeTree : Dialog_NodeTree
    {
        private static readonly AccessTools.FieldRef<DiaOption, string> OptionText =
            AccessTools.FieldRefAccess<DiaOption, string>("text");
        private static readonly Action<DiaOption> ActivateOption =
            AccessTools.MethodDelegate<Action<DiaOption>>(AccessTools.Method(typeof(DiaOption), "Activate"));

        private readonly string portraitPath;
        private readonly float interactiveAt;
        private readonly MunoCommFrame frame = new();
        private readonly MunoCommChoices<DiaOption> choices = new();
        public override Vector2 InitialSize => MunoCommFrame.Size;
        protected override float Margin => 0f;

        //设置管理员立绘、通讯音效及结局窗口的防误触延迟。
        public Dialog_MunoCommNodeTree(DiaNode root, string title,
            string portraitPath = "UI/MunoCommManagers", bool delayInteractivity = false)
            : base(root, delayInteractivity, radioMode: true, title: title)
        {
            this.portraitPath = portraitPath;
            interactiveAt = Time.realtimeSinceStartup + (delayInteractivity ? 1f : 0f);
            doWindowBackground = false;
            doCloseX = false;
            doCloseButton = false;
            preventCameraMotion = false;
            closeOnCancel = !delayInteractivity;
            closeOnClickedOutside = !delayInteractivity;
        }

        //为融入申请创建同样式的确认和取消选项。
        public static Dialog_MunoCommNodeTree CreateConfirmation(string text, Action confirm)
        {
            var node = new DiaNode(text);
            node.options.Add(new DiaOption("Confirm".Translate()) { action = confirm, resolveTree = true });
            node.options.Add(new DiaOption("GoBack".Translate()) { resolveTree = true });
            return new Dialog_MunoCommNodeTree(node, "缪诺聚落管理员");
        }

        //服务和确认页面保留原版节点的禁用原因、执行动作和防误触延迟。
        public override void DoWindowContents(Rect inRect)
        {
            bool interactive = Time.realtimeSinceStartup >= interactiveAt;
            string name = portraitPath == MunoCommServiceMenu.MilitaryPortraitPath ? "军事管理员"
                : portraitPath == MunoCommServiceMenu.LogisticsPortraitPath ? "后勤管理员" : "聚落管理员";
            if (frame.Draw(inRect, title, name, MunoCommUIConfigUtility.HomePortrait(), portraitPath, false))
            {
                if (interactive) Close();
                return;
            }

            foreach (DiaOption option in curNode.options)
                choices.Add(option, OptionText(option), option.disabled, option.disabledReason);
            DiaOption selected = choices.Draw(frame.Content, curNode.text.Resolve(), interactive: interactive);
            if (selected != null) ActivateOption(selected);
        }
    }
}
