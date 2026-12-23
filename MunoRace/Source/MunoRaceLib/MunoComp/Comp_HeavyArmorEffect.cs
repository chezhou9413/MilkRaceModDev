using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //配置重型动力甲的运动增强效果。
    public class CompProperties_HeavyArmorEffect : CompProperties
    {
        public HediffDef motionBoostHediff;

        //绑定动力甲的运动增强组件。
        public CompProperties_HeavyArmorEffect()
        {
            compClass = typeof(Comp_HeavyArmorEffect);
        }
    }

    //根据开关和穿戴者的乳源质余量维持运动增强效果。
    public class Comp_HeavyArmorEffect : ThingComp, IArmorGizmoProvider
    {
        private bool motionBoostEnabled = true;

        private CompProperties_HeavyArmorEffect Props
        {
            get { return (CompProperties_HeavyArmorEffect)props; }
        }

        //穿上动力甲时按当前开关状态启动系统。
        public override void Notify_Equipped(Pawn pawn)
        {
            base.Notify_Equipped(pawn);
            if (motionBoostEnabled)
            {
                TryApplyMotionBoost(pawn);
            }
        }

        //脱下动力甲时结束增强效果。
        public override void Notify_Unequipped(Pawn pawn)
        {
            base.Notify_Unequipped(pawn);
            RemoveMotionBoost(pawn);
        }

        //定期检查开关状态，在乳源质恢复后重新启动系统。
        public override void CompTick()
        {
            base.CompTick();
            if (!parent.IsHashIntervalTick(60))
            {
                return;
            }

            Pawn wearer = (parent as Apparel)?.Wearer;
            if (wearer == null || Props.motionBoostHediff == null)
            {
                return;
            }

            bool hasHediff = wearer.health.hediffSet.GetFirstHediffOfDef(Props.motionBoostHediff) != null;
            if (motionBoostEnabled && !hasHediff)
            {
                TryApplyMotionBoost(wearer);
            }
            else if (!motionBoostEnabled && hasHediff)
            {
                RemoveMotionBoost(wearer);
            }
        }

        //显示运动增强开关和实际生效的属性加成。
        public IEnumerable<Gizmo> GetArmorGizmos(Pawn pawn, Comp_GalactogenStorageArmor storageComp)
        {
            if (Props.motionBoostHediff == null)
            {
                yield break;
            }

#if RW_1_7
            HediffStage stage = Props.motionBoostHediff.stages[0];
            float speed = stage.statFactors.GetStatFactorFromList(StatDefOf.MoveSpeed);
            float dodge = stage.statOffsets.GetStatOffsetFromList(StatDefOf.MeleeDodgeChance);
            string description = $"开启后持续消耗乳源质，移动速度提高至原来的 {speed.ToStringPercent()}，近战闪避增加 {dodge:0.##} 点。";
#else
            string description = "开启后提升移动速度 +10% 与近战闪避率 +10%";
#endif
            yield return new Command_Toggle
            {
                defaultLabel = "激活运动增强系统",
                defaultDesc = description,
                icon = ContentFinder<Texture2D>.Get("UI/Commands/LaunchReport", true),
                isActive = delegate { return motionBoostEnabled; },
                toggleAction = delegate
                {
                    motionBoostEnabled = !motionBoostEnabled;
                    if (motionBoostEnabled)
                    {
                        TryApplyMotionBoost(pawn);
                    }
                    else
                    {
                        RemoveMotionBoost(pawn);
                    }
                }
            };
        }

        //乳源质充足时为穿戴者附加增强效果。
        private void TryApplyMotionBoost(Pawn pawn)
        {
            if (Props.motionBoostHediff == null || pawn.health.hediffSet.GetFirstHediffOfDef(Props.motionBoostHediff) != null)
            {
                return;
            }

            ThingComp_Galactogen galComp = pawn.GetComp<ThingComp_Galactogen>();
            if (galComp == null || galComp.CurrentGalactogen <= galComp.MinGalactogen)
            {
                return;
            }

            Hediff hediff = pawn.health.AddHediff(Props.motionBoostHediff, pawn.health.hediffSet.GetNotMissingParts().FirstOrFallback(r => r.def == BodyPartDefOf.Torso));
            HediffComp_RemoveIfApparelDropped removeComp = hediff?.TryGetComp<HediffComp_RemoveIfApparelDropped>();
            if (removeComp != null)
            {
                removeComp.wornApparel = (Apparel)parent;
            }
        }

        //移除穿戴者身上的运动增强效果。
        private void RemoveMotionBoost(Pawn pawn)
        {
            if (Props.motionBoostHediff == null)
            {
                return;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(Props.motionBoostHediff);
            if (hediff != null)
            {
                pawn.health.RemoveHediff(hediff);
            }
        }

        //保存运动增强开关状态。
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref motionBoostEnabled, "motionBoostEnabled", true);
        }
    }
}
