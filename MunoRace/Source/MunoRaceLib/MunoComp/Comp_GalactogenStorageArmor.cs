using MunoRaceLib.MunoDefRef;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //为装甲组件提供额外操作按钮。
    public interface IArmorGizmoProvider
    {
        IEnumerable<Gizmo> GetArmorGizmos(Pawn pawn, Comp_GalactogenStorageArmor storageComp);
    }

    //定义装甲乳源质浓浆槽、喷气跳跃和相关音效参数。
    public class CompProperties_GalactogenStorageArmor : CompProperties
    {
        public int slotCapacity = 5;
        public int jumpConcentratedCost = 0;
        public float jumpRange = 0f;
        public float jumpMinRange = 0f;
        public string slotLabel = "装甲乳源质浓浆槽";
        public bool isSharedReserve;
        public string soundLandingDefName = "Longjump_Land";

        //绑定装甲浓浆储存组件的运行类型。
        public CompProperties_GalactogenStorageArmor()
        {
            compClass = typeof(Comp_GalactogenStorageArmor);
        }
    }

    //保存装甲内乳源质浓浆数量，并提供跳跃、卸载和状态按钮。
    public class Comp_GalactogenStorageArmor : ThingComp
    {
        private int slotCount;
        private SoundDef landingSound;

        private CompProperties_GalactogenStorageArmor Props
        {
            get { return (CompProperties_GalactogenStorageArmor)props; }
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

        //返回当前穿戴装备储槽在 Gizmo 中显示的名称。
        public string SlotLabel
        {
            get { return Props.slotLabel.NullOrEmpty() ? "装甲乳源质浓浆槽" : Props.slotLabel; }
        }

        //返回当前储槽是否作为武器与装甲共用的备用储存罐。
        public bool IsSharedReserve
        {
            get { return Props.isSharedReserve; }
        }

        private SoundDef LandingSound
        {
            get
            {
                if (landingSound == null && !Props.soundLandingDefName.NullOrEmpty())
                {
                    landingSound = DefDatabase<SoundDef>.GetNamed(Props.soundLandingDefName, false);
                }

                return landingSound;
            }
        }

        //向装甲浓浆槽中加入指定数量浓浆，并返回实际加入数量。
        public int AddSlot(int amount)
        {
            int canAdd = SlotCapacity - slotCount;
            int actual = Mathf.Min(amount, canAdd);
            slotCount += actual;
            return actual;
        }

        //消耗指定数量的装甲浓浆槽，数量不足时返回失败。
        public bool ConsumeSlot(int amount)
        {
            if (slotCount < amount)
            {
                return false;
            }

            slotCount -= amount;
            return true;
        }

        //从当前槽位中移除不超过指定数量的浓浆，并返回实际移除量。
        public int RemoveSlots(int amount)
        {
            int removed = Mathf.Min(Mathf.Max(0, amount), slotCount);
            slotCount -= removed;
            return removed;
        }

        //检查装甲浓浆槽是否有足够数量供能力使用。
        public bool HasEnough(int amount)
        {
            return slotCount >= amount;
        }

        //为装甲主动能力消耗浓浆槽，并在不足时提示玩家。
        public bool TryConsumeForAbility(Pawn pawn, int amount)
        {
            return GalactogenStorageUtility.TryConsume(pawn, this, amount, "装甲浓浆槽与储存罐均不足。");
        }

        //生成装甲浓浆槽状态、喷气系统与共享储存罐卸载按钮。
        public IEnumerable<Gizmo> GetStorageGizmos(Pawn pawn)
        {
            if (Props.jumpRange > 0f && Props.jumpConcentratedCost > 0)
            {
                bool readyToJump = pawn.Spawned && pawn.Map != null && !pawn.Dead && !pawn.Downed;
                bool hasEnough = GalactogenStorageUtility.HasEnough(pawn, this, Props.jumpConcentratedCost);
                bool canJump = readyToJump && hasEnough;
                string rangeText = Props.jumpMinRange > 0f
                    ? Props.jumpMinRange.ToString("F0") + "~" + Props.jumpRange.ToString("F0") + " 格"
                    : "最远 " + Props.jumpRange.ToString("F1") + " 格";
                yield return new Command_Action
                {
                    defaultLabel = "激活喷气系统",
                    defaultDesc = "消耗槽内 " + Props.jumpConcentratedCost + " 个乳源质浓浆进行远距离跳跃\n（范围 "
                        + rangeText + "）\n当前槽内浓浆："
                        + slotCount + "/" + SlotCapacity,
                    icon = ContentFinder<Texture2D>.Get("UI/Abilities/MechLongJump", true),
                    Disabled = !canJump,
                    disabledReason = !readyToJump ? "当前状态无法起跳" : "装甲浓浆槽与储存罐均不足",
                    action = delegate { StartJumpTargeting(pawn); }
                };
            }

            if (IsSharedReserve && slotCount > 0 && pawn.Spawned && pawn.Map != null && !pawn.Dead && !pawn.Downed)
            {
                yield return new Command_Action
                {
                    defaultLabel = "取出储存浓浆",
                    defaultDesc = "将储存罐中的 " + slotCount + " 份乳源质浓浆卸载到地面。",
                    icon = MunoDefDataRef.MunoRace_ConcentratedMulacte.uiIcon,
                    action = delegate { EjectStoredSlurry(pawn); }
                };
            }

            yield return new Gizmo_GalactogenArmorSlotBar(this);
        }

        //将共享储存罐中保存的乳源质浓浆卸载到角色脚下。
        private void EjectStoredSlurry(Pawn pawn)
        {
            if (slotCount <= 0 || pawn?.Map == null || !pawn.Spawned)
            {
                return;
            }

            int amount = RemoveSlots(slotCount);
            if (amount <= 0)
            {
                return;
            }

            Thing slurry = ThingMaker.MakeThing(MunoDefDataRef.MunoRace_ConcentratedMulacte);
            slurry.stackCount = amount;
            GenPlace.TryPlaceThing(slurry, pawn.Position, pawn.Map, ThingPlaceMode.Near);
        }

        //开始喷气跳跃目标选择流程，并校验距离与视线。
        private void StartJumpTargeting(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed)
            {
                return;
            }

            TargetingParameters targetParams = new TargetingParameters
            {
                canTargetLocations = true,
                canTargetPawns = false,
                canTargetBuildings = false
            };

            Find.Targeter.BeginTargeting(
                targetParams,
                delegate (LocalTargetInfo target)
                {
                    if (!pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed)
                    {
                        return;
                    }

                    if (!GalactogenStorageUtility.TryConsume(pawn, this, Props.jumpConcentratedCost, "装甲浓浆槽与储存罐均不足，无法跳跃。"))
                    {
                        return;
                    }

                    VerbProperties verbProps = new VerbProperties
                    {
                        verbClass = typeof(Verb_CastAbilityJump),
                        soundLanding = LandingSound,
                        flightEffecterDef = DefDatabase<EffecterDef>.GetNamed("JumpFlightEffect", false),
                        flyWithCarriedThing = false
                    };
#if RW_1_7
                    //空中绘制使用角色朝向，落地时则会读取飞行物的朝向。
                    pawn.rotationTracker.FaceCell(target.Cell);
                    if (JumpUtility.DoJump(pawn, target, null, verbProps) && pawn.ParentHolder is PawnFlyer flyer)
                    {
                        flyer.Rotation = pawn.Rotation;
                    }
#else
                    JumpUtility.DoJump(pawn, target, null, verbProps);
#endif
                },
                null,
                delegate (LocalTargetInfo target)
                {
                    if (!pawn.Spawned || pawn.Map == null || !target.Cell.IsValid || !target.Cell.InBounds(pawn.Map))
                    {
                        return false;
                    }

                    if (!JumpUtility.ValidJumpTarget(pawn, pawn.Map, target.Cell))
                    {
                        return false;
                    }

                    float distSq = pawn.Position.DistanceToSquared(target.Cell);
                    return distSq >= Props.jumpMinRange * Props.jumpMinRange
                        && distSq <= Props.jumpRange * Props.jumpRange
                        && GenSight.LineOfSight(pawn.Position, target.Cell, pawn.Map);
                },
                pawn,
                null,
                null,
                true,
                null,
                delegate
                {
                    if (!pawn.Spawned || pawn.Map == null)
                    {
                        return;
                    }

                    GenDraw.DrawRadiusRing(pawn.Position, Props.jumpRange, Color.white);
                    if (Props.jumpMinRange > 0f)
                    {
                        GenDraw.DrawRadiusRing(pawn.Position, Props.jumpMinRange, Color.red);
                    }
                }
            );
        }

        //保存和读取装甲内当前浓浆槽数量。
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref slotCount, "slotCount", 0);
        }
    }

    //显示装甲浓浆槽状态的分格 Gizmo。
    public class Gizmo_GalactogenArmorSlotBar : Gizmo
    {
        private readonly Comp_GalactogenStorageArmor comp;
        private static readonly Color ColorFull = new Color(0.35f, 0.82f, 1f);
        private static readonly Color ColorEmpty = new Color(0.2f, 0.2f, 0.2f);

        //绑定需要显示状态的装甲浓浆储存组件。
        public Gizmo_GalactogenArmorSlotBar(Comp_GalactogenStorageArmor comp)
        {
            this.comp = comp;
            Order = -99f;
        }

        //返回 Gizmo 在命令栏中的固定宽度。
        public override float GetWidth(float maxWidth)
        {
            return Mathf.Min(maxWidth, 160f);
        }

        //绘制装甲浓浆槽标题、当前数量与分格槽位。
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
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.WordWrap = false;
                float labelHeight = Text.LineHeightOf(GameFont.Tiny) + 4f;
                Rect labelRect = new Rect(outerRect.x + 4f, outerRect.y + 4f, outerRect.width - 8f, labelHeight);
                Widgets.Label(labelRect, comp.SlotLabel + "  " + comp.SlotCount + "/" + comp.SlotCapacity);

                float cellW = (outerRect.width - 12f) / comp.SlotCapacity;
                float cellH = 30f;
                float cellY = labelRect.yMax + 7f;
                for (int i = 0; i < comp.SlotCapacity; i++)
                {
                    Rect cell = new Rect(outerRect.x + 6f + i * cellW, cellY, cellW - 3f, cellH);
                    Widgets.DrawBoxSolid(cell, i < comp.SlotCount ? ColorFull : ColorEmpty);
                    Widgets.DrawBox(cell, 1);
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
