using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //定义武器可储存乳源质浓浆的槽位容量、自动汲取模式和可用特殊模式。
    public class CompProperties_GalactogenStorageWeapon : CompProperties
    {
        public int slotCapacity = 3;
        public float gelShotRange = 33f;
        public bool showGelShot = true;
        public string slotLabel = "粘胶弹浓浆槽";
        public bool autoDrawFromWearer;
        public float galactogenPerCharge = 100f;

        //初始化武器浓浆储存组件的运行类型。
        public CompProperties_GalactogenStorageWeapon()
        {
            compClass = typeof(Comp_GalactogenStorageWeapon);
        }
    }

    //保存武器内乳源质充能槽位与自动汲取缓冲，并为特殊能力消耗与状态显示提供接口。
    public class Comp_GalactogenStorageWeapon : ThingComp
    {
        private int slotCount;
        private float drawnGalactogen;
        private Ability_GalactogenGelShot cachedGelShotAbility;

        private CompProperties_GalactogenStorageWeapon Props
        {
            get { return (CompProperties_GalactogenStorageWeapon)props; }
        }

        public int SlotCount
        {
            get { return slotCount; }
        }

        public int SlotCapacity
        {
            get { return Props.slotCapacity; }
        }

        public bool SlotFull
        {
            get { return slotCount >= SlotCapacity; }
        }

        public bool AutoDrawFromWearer
        {
            get { return Props.autoDrawFromWearer; }
        }

        public float GalactogenPerCharge
        {
            get { return Props.galactogenPerCharge > 0f ? Props.galactogenPerCharge : 100f; }
        }

        public float DrawnGalactogen
        {
            get { return drawnGalactogen; }
        }

        public float DrawnProgress
        {
            get { return Mathf.Clamp01(drawnGalactogen / GalactogenPerCharge); }
        }

        public string SlotLabel
        {
            get { return Props.slotLabel.NullOrEmpty() ? "武器浓浆槽" : Props.slotLabel; }
        }

        //生成当前武器充能槽状态与可用特殊能力按钮。
        public IEnumerable<Gizmo> GetStorageGizmos(Pawn pawn)
        {
            yield return new Gizmo_GalactogenWeaponSlotBar(this, pawn);
            if (Props.showGelShot)
            {
                Gizmo gelGizmo = GetGelShotAbility(pawn).GetGizmos().FirstOrDefault();
                if (gelGizmo != null)
                {
                    yield return gelGizmo;
                }
            }
        }

        //获取绑定当前持有者的化合粘胶弹能力实例，避免每帧重建能力与 VerbTracker。
        public Ability_GalactogenGelShot GetGelShotAbility(Pawn pawn)
        {
            if (pawn == null || cachedGelShotAbility?.pawn != pawn)
            {
                cachedGelShotAbility = new Ability_GalactogenGelShot(pawn, MunoDefRef.MunoDefDataRef.Muno_GalactogenGelShot);
            }

            return cachedGelShotAbility;
        }

        //向自动汲取缓冲注入乳源质，满额后自动转化为一格充能槽。
        public void AddDrawnGalactogen(float amount)
        {
            if (amount <= 0f || SlotFull)
            {
                return;
            }

            drawnGalactogen += amount;
            float unit = GalactogenPerCharge;
            while (drawnGalactogen >= unit && !SlotFull)
            {
                drawnGalactogen -= unit;
                slotCount++;
            }

            if (SlotFull)
            {
                drawnGalactogen = 0f;
            }
        }

        //从已汲取缓冲中扣除指定乳源质并返回实际扣除量。
        public float ConsumeDrawnGalactogen(float amount)
        {
            float actual = Mathf.Min(Mathf.Max(0f, amount), drawnGalactogen);
            drawnGalactogen -= actual;
            return actual;
        }

        //向武器浓浆槽中加入指定数量浓浆，并返回实际加入数量。
        public int AddSlot(int amount)
        {
            int canAdd = SlotCapacity - slotCount;
            int actual = Mathf.Min(amount, canAdd);
            slotCount += actual;
            return actual;
        }

        //从武器浓浆槽中移除不超过现有数量的槽位，并返回实际移除数量。
        public int RemoveSlots(int amount)
        {
            int actual = Mathf.Min(Mathf.Max(0, amount), slotCount);
            slotCount -= actual;
            return actual;
        }

        //检查武器浓浆槽中是否有足够数量供能力消耗。
        public bool HasEnough(int amount)
        {
            return slotCount >= amount;
        }

        //消耗指定数量的武器浓浆槽，数量不足时返回失败。
        public bool ConsumeSlot(int amount)
        {
            if (slotCount < amount)
            {
                return false;
            }

            slotCount -= amount;
            return true;
        }

        //为武器特殊射击消耗充能槽，并在不足时给玩家提示。
        public bool TryConsumeForGelShot(Pawn pawn, int amount)
        {
            string reason = GalactogenStorageUtility.GetWeaponUnavailableReason(pawn, this, "机炮乳源质充能不足，无法发射化合粘胶弹。");
            return GalactogenStorageUtility.TryConsume(pawn, this, amount, reason);
        }

        //保存和读取武器内当前充能槽数量与自动汲取进度。
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref slotCount, "slotCount", 0);
            Scribe_Values.Look(ref drawnGalactogen, "drawnGalactogen", 0f);
        }
    }

    //显示武器乳源质充能槽与自动汲取联动状态的分格 Gizmo。
    public class Gizmo_GalactogenWeaponSlotBar : Gizmo
    {
        private readonly Comp_GalactogenStorageWeapon comp;
        private readonly Pawn pawn;
        private static readonly Color ColorFull = new Color(0.35f, 0.82f, 1f);
        private static readonly Color ColorCharging = new Color(0.55f, 0.92f, 0.85f);
        private static readonly Color ColorEmpty = new Color(0.2f, 0.2f, 0.2f);

        //绑定需要显示状态的武器充能储存组件与持有者。
        public Gizmo_GalactogenWeaponSlotBar(Comp_GalactogenStorageWeapon comp, Pawn pawn)
        {
            this.comp = comp;
            this.pawn = pawn;
            Order = -98f;
        }

        //返回 Gizmo 在命令栏中的固定宽度。
        public override float GetWidth(float maxWidth)
        {
            return 144f;
        }

        //绘制武器充能槽标题、分格槽位以及自动汲取进度或缺失供能服提示。
        public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
        {
            Rect outerRect = new Rect(topLeft.x, topLeft.y, GetWidth(maxWidth), 75f);
            Widgets.DrawWindowBackground(outerRect);

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            bool oldWordWrap = Text.WordWrap;
            Color oldColor = GUI.color;
            try
            {
                Rect labelRect = new Rect(outerRect.x + 4f, outerRect.y + 4f, outerRect.width - 8f, Text.LineHeightOf(GameFont.Tiny) + 4f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.WordWrap = false;
                Widgets.Label(labelRect, comp.SlotLabel + "  " + comp.SlotCount + "/" + comp.SlotCapacity);

                float cellW = (outerRect.width - 12f) / comp.SlotCapacity;
                float cellH = comp.AutoDrawFromWearer ? 22f : 30f;
                float cellY = outerRect.y + 28f;
                for (int i = 0; i < comp.SlotCapacity; i++)
                {
                    Rect cell = new Rect(outerRect.x + 6f + i * cellW, cellY, cellW - 3f, cellH);
                    Widgets.DrawBoxSolid(cell, i < comp.SlotCount ? ColorFull : ColorEmpty);
                    Widgets.DrawBox(cell, 1);
                }

                if (comp.AutoDrawFromWearer)
                {
                    Rect statusRect = new Rect(outerRect.x + 6f, cellY + cellH + 4f, outerRect.width - 12f, 16f);
                    if (!GalactogenWeaponLinkUtility.HasLinkApparel(pawn))
                    {
                        GUI.color = new Color(1f, 0.55f, 0.55f);
                        Widgets.Label(statusRect, "未穿戴供能服装");
                    }
                    else if (!comp.SlotFull)
                    {
                        Widgets.DrawBoxSolid(statusRect, ColorEmpty);
                        if (comp.DrawnProgress > 0f)
                        {
                            Widgets.DrawBoxSolid(new Rect(statusRect.x, statusRect.y, statusRect.width * comp.DrawnProgress, statusRect.height), ColorCharging);
                        }
                        Widgets.DrawBox(statusRect, 1);
                        Widgets.Label(statusRect, "汲取 " + comp.DrawnProgress.ToStringPercent());
                    }
                    else
                    {
                        GUI.color = ColorCharging;
                        Widgets.Label(statusRect, "联动充能已满");
                    }
                }
            }
            finally
            {
                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                Text.WordWrap = oldWordWrap;
                GUI.color = oldColor;
            }

            return new GizmoResult(GizmoState.Clear);
        }
    }
}
