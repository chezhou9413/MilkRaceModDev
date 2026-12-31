using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld;

//将一句对白和所有答复排在同一个可滚动的对话框中。
internal sealed class MunoCommChoices<T>
{
    private const float Inset = 16f;
    private const float Gap = 8f;
    private readonly List<(T action, string text, bool disabled, string reason, float rowHeight, float reasonHeight)> choices = new(5);
    private Vector2 scroll;
    private string previousText;

    //按显示顺序登记本帧可见的答复。
    internal void Add(T action, string text, bool disabled = false, string reason = null)
    {
        choices.Add((action, text, disabled, reason, 0f, 0f));
    }

    //按完整对白预留高度，逐字显示期间选项保持固定。
    internal T Draw(Rect area, string text, MunoTypewriterTextState typewriter = null, bool interactive = true)
    {
        GameFont font = Text.Font;
        TextAnchor anchor = Text.Anchor;
        bool wrap = Text.WordWrap;
        Color color = GUI.color;
        try
        {
            if (previousText != text)
            {
                previousText = text;
                scroll = Vector2.zero;
            }

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = Color.white;
            float width = area.width - Inset * 2f;
            float height = Measure(width, text, out float textHeight);
            bool overflow = height + Inset * 2f > area.height;
            if (overflow)
            {
                width -= 18f;
                height = Measure(width, text, out textHeight);
            }

            area.height = Mathf.Min(area.height, height + Inset * 2f);
            MunoCommUIStyle.DrawBorder(area, MunoCommFrame.Cyan, 4);
            if (!overflow)
                return DrawRows(area.ContractedBy(Inset), text, textHeight, typewriter, interactive);

            //左右各多留十像素，让整行都能响应鼠标。
            Rect view = new(0f, 0f, width + 20f, height);
            Widgets.BeginScrollView(area.ContractedBy(Inset - 10f, Inset), ref scroll, view);
            try
            {
                return DrawRows(view.ContractedBy(10f, 0f), text, textHeight, typewriter, interactive);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }
        finally
        {
            choices.Clear();
            GUI.color = color;
            Text.Font = font;
            Text.Anchor = anchor;
            Text.WordWrap = wrap;
        }
    }

    //按粗体预留可选行的高度，避免悬停时换行被裁切。
    private float Measure(float width, string text, out float textHeight)
    {
        textHeight = Mathf.Ceil(Mathf.Max(Text.LineHeight, Text.CalcHeight(text, width))) + 4f;
        float height = textHeight;
        GUIStyle style = Text.CurFontStyle;
        FontStyle oldStyle = style.fontStyle;
        try
        {
            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                style.fontStyle = choice.disabled ? oldStyle : FontStyle.Bold;
                choice.rowHeight = Mathf.Max(48f, Mathf.Ceil(Text.CalcHeight(choice.text, width)) + 16f);
                if (choice.disabled && !choice.reason.NullOrEmpty())
                {
                    Text.Font = GameFont.Small;
                    choice.reasonHeight = Mathf.Ceil(Text.CalcHeight(choice.reason, width)) + 6f;
                    Text.Font = GameFont.Medium;
                }
                choices[i] = choice;
                height += Gap + choice.rowHeight + choice.reasonHeight;
            }
        }
        finally
        {
            style.fontStyle = oldStyle;
        }
        return height;
    }

    //选项按顺序各占一行，禁用原因紧跟对应按钮。
    private T DrawRows(Rect rect, string text, float textHeight, MunoTypewriterTextState typewriter, bool interactive)
    {
        Rect prompt = new(rect.x, rect.y, rect.width, textHeight);
        Widgets.Label(prompt, typewriter?.VisibleText() ?? text);
        if (typewriter != null && Widgets.ButtonInvisible(prompt, false)) typewriter.Complete();

        float y = prompt.yMax;
        foreach (var choice in choices)
        {
            Rect button = new(rect.x - 10f, y + Gap, rect.width + 20f, choice.rowHeight);
            if (MunoCommFrame.Button(button, choice.text, interactive && !choice.disabled))
                return choice.action;
            y = button.yMax;
            if (choice.reasonHeight == 0f) continue;
            MunoCommFrame.Label(new Rect(rect.x, y, rect.width, choice.reasonHeight), choice.reason,
                TextAnchor.UpperLeft, new Color(0.95f, 0.9f, 0.8f), GameFont.Small);
            y += choice.reasonHeight;
        }
        return default;
    }
}
