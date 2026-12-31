using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld;

//各管理员使用相同的通讯终端外框、立绘栏和文字按钮。
[StaticConstructorOnStartup]
internal sealed class MunoCommFrame
{
    internal static readonly Color Cyan = new Color32(12, 188, 232, 255);
    private static readonly Color Header = new Color32(55, 55, 64, 255);
    private static readonly Color Control = new Color32(33, 33, 39, 255);
    private static readonly Color Disabled = new Color32(191, 191, 191, 255);
    private static readonly Texture2D Logo = ContentFinder<Texture2D>.Get("UI/MunoLogo");
    private static readonly Texture2D Background = CreateBackground();
    private static readonly Texture2D Scan = CreateScan();
    private static readonly Texture2D HeaderTab = CreateHeaderTab();

    internal static Vector2 Size => new(Mathf.Min(1024f, UI.screenWidth - 20f), Mathf.Min(708f, UI.screenHeight - 12f));
    internal Rect Content { get; private set; }
    internal Rect Footer { get; private set; }
    internal bool Back { get; private set; }

    //立绘、对白框和底部操作按可用窗口尺寸排布。
    internal bool Draw(Rect rect, string title, string name, MunoCommPortraitLayout layout, string portraitPath, bool showBack)
    {
        Color oldColor = GUI.color;
        GUI.color = Color.white;
        try
        {
            DrawBackground(new Rect(rect.x, rect.y + 70f, rect.width, rect.height - 70f));
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 70f), Header);
            GUI.DrawTexture(new Rect(rect.xMax - 274f, rect.y + 46f, 260f, 24f), HeaderTab);
            GUI.DrawTexture(new Rect(rect.x + 20f, rect.y + 24f, 32f, 32f), Logo);
            Label(new Rect(rect.x + 62f, rect.y + 10f, rect.width - 156f, 58f), title, TextAnchor.MiddleLeft, Color.white);

            Rect close = new(rect.xMax - 44f, rect.y + 12f, 30f, 30f);
            Back = showBack && Icon(new Rect(close.x - 37f, close.y, 30f, 30f), TexUI.ArrowTexLeft, "返回");
            if (Icon(close, TexButton.CloseXSmall, "关闭")) return true;

            Rect body = new(rect.x + 13f, rect.y + 75f, rect.width - 26f, rect.height - 83f);
            MunoCommUIStyle.DrawBorder(body, Cyan, 4);
            float x = body.x + body.width * 0.38f;
            float y = body.y + body.height * 0.105f;
            float footerHeight = Mathf.Max(48f, Text.LineHeightOf(GameFont.Medium) + 16f);
            Footer = new Rect(x, body.y + body.height * 0.795f, body.width * 0.53f, footerHeight);
            Content = new Rect(x, y, Footer.width, Footer.y - y - 16f);

            Rect portrait = new(body.x + 7f, body.y + 12f, x - body.x - 15f, Footer.center.y - body.y - 7f);
            Rect caption = new(portrait.x, portrait.yMax + 13f, portrait.width, Text.LineHeightOf(GameFont.Medium) + 12f);
            portrait.x += layout.imageOffsetX;
            portrait.y += layout.imageOffsetY;
            string path = portraitPath.NullOrEmpty() ? layout.texPath : portraitPath;
            Widgets.DrawTextureFitted(portrait, ContentFinder<Texture2D>.Get(path), layout.imageScale);
            Label(caption, name, TextAnchor.MiddleCenter, Color.white);
            return false;
        }
        finally
        {
            GUI.color = oldColor;
        }
    }

    //标题栏图标提供独立的悬停提示和点击区域。
    private static bool Icon(Rect rect, Texture2D texture, string tip)
    {
        Widgets.DrawBoxSolid(rect, Mouse.IsOver(rect) ? Cyan : Control);
        Widgets.DrawTextureFitted(rect, texture, 0.56f);
        TooltipHandler.TipRegion(rect, tip);
        return Widgets.ButtonInvisible(rect);
    }

    //悬停或已选的文字选项使用白底和加粗黑字。
    internal static bool Button(Rect rect, string text, bool active = true, bool centered = false,
        GameFont font = GameFont.Medium, bool selected = false)
    {
        bool highlighted = active && (selected || Mouse.IsOver(rect));
        if (highlighted) Widgets.DrawBoxSolid(rect, Color.white);
        Color color = !active ? Disabled : highlighted ? Color.black : Color.white;
        Label(rect.ContractedBy(10f, 0f), text, centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
            color, font, bold: highlighted);
        return active && Widgets.ButtonInvisible(rect);
    }

    //绘制文字后恢复原来的字体、对齐方式和颜色。
    internal static void Label(Rect rect, string text, TextAnchor anchor, Color color,
        GameFont font = GameFont.Medium, bool bold = false, bool singleLine = false)
    {
        GameFont oldFont = Text.Font;
        TextAnchor oldAnchor = Text.Anchor;
        bool oldWrap = Text.WordWrap;
        Color oldColor = GUI.color;
        Text.Font = font;
        GUIStyle style = Text.CurFontStyle;
        FontStyle oldStyle = style.fontStyle;
        try
        {
            if (bold) style.fontStyle = FontStyle.Bold;
            Text.Anchor = anchor;
            Text.WordWrap = !singleLine;
            GUI.color = color;
            if (singleLine && Text.CalcSize(text).x > rect.width)
            {
                TooltipHandler.TipRegion(rect, text);
                text = text.Truncate(rect.width);
            }
            Widgets.Label(rect, text);
        }
        finally
        {
            style.fontStyle = oldStyle;
            GUI.color = oldColor;
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            Text.WordWrap = oldWrap;
        }
    }

    //扫光仅绘制在背景内，暂停游戏时也按实际时间移动。
    private static void DrawBackground(Rect rect)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.DrawTexture(rect, Background);
        float progress = Time.realtimeSinceStartup % 6.8f / (6.8f * 0.86f);
        if (progress >= 1f) return;

        float height = rect.height * 0.2f;
        float top = rect.y - height + (rect.height + height) * progress;
        float start = Mathf.Max(top, rect.y);
        float visible = Mathf.Min(top + height, rect.yMax) - start;
        Widgets.DrawTexturePart(new Rect(rect.x, start, rect.width, visible),
            new Rect(0f, (start - top) / height, 1f, visible / height), Scan);
    }

    //把灰蓝渐变、暗角和每四行一组的扫描线合成一张底图。
    private static Texture2D CreateBackground()
    {
        const int width = 64, height = 638;
        Texture2D texture = new(width, height, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[width * height];
        Color top = new Color32(96, 102, 105, 255);
        Color bottom = new Color32(72, 77, 80, 255);
        Color edge = new Color32(4, 19, 28, 255);
        for (int y = 0; y < height; y++)
        {
            float v = y / (height - 1f);
            Color row = Color.Lerp(top, bottom, v);
            float dy = (v - 0.43f) / 0.57f;
            for (int x = 0; x < width; x++)
            {
                float dx = x * 2f / (width - 1f) - 1f;
                float radius = Mathf.Sqrt((dx * dx + dy * dy) * 0.5f);
                Color color = Color.Lerp(row, edge, Mathf.InverseLerp(0.35f, 1f, radius) * 0.2f);
                pixels[(height - 1 - y) * width + x] = (y % 4) switch
                {
                    0 => Color.Lerp(color, new Color32(6, 20, 29, 255), 0.17f),
                    3 => Color.Lerp(color, new Color32(161, 234, 255, 255), 0.05f),
                    _ => color
                };
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    //扫光下缘为窄亮线，两侧平滑过渡到透明。
    private static Texture2D CreateScan()
    {
        Texture2D texture = new(1, 128, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
        Color tail = new Color32(61, 210, 255, 10);
        Color glow = new Color32(81, 221, 255, 31);
        Color line = new Color32(181, 248, 255, 66);
        Color front = new Color32(101, 219, 255, 10);
        for (int y = 0; y < 128; y++)
        {
            Color color = y switch
            {
                <= 58 => Color.Lerp(new Color32(61, 210, 255, 0), tail, y / 58f),
                <= 97 => Color.Lerp(tail, glow, (y - 58) / 39f),
                <= 99 => Color.Lerp(glow, line, (y - 97) / 2f),
                _ => Color.Lerp(front, new Color32(101, 219, 255, 0), (y - 100) / 27f)
            };
            texture.SetPixel(0, 127 - y, color);
        }
        texture.Apply();
        return texture;
    }

    //标题栏右下角使用两侧带斜边的浅色饰条。
    private static Texture2D CreateHeaderTab()
    {
        Texture2D texture = new(260, 24, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[260 * 24];
        Color fill = new Color32(231, 242, 255, 255);
        for (int y = 0; y < 24; y++)
            for (int x = y; x < 260 - y; x++)
                pixels[y * 260 + x] = fill;
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
