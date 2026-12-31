using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoWorld
{
    //绘制通讯终端共用的边框。
    public static class MunoCommUIStyle
    {
        //为指定区域绘制描边，避免窗口层级在深色背景中混成一片。
        public static void DrawBorder(Rect rect, Color color, int thickness = 1)
        {
            Color oldColor = GUI.color;
            GUI.color = color;
            Widgets.DrawBox(rect, thickness);
            GUI.color = oldColor;
        }
    }
}
