using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoBiotech.Health
{
    //让附着酸液对最多三个非骨骼外部部位缓慢腐蚀，在一小时内达到部位生命值九成的上限。
    public class Hediff_MunoAcidGel : Hediff_MunoCoating
    {
        private const int MaxCorrodedParts = 3;
        private const int PulseIntervalTicks = 250;
        private const float FullRampTicks = 2500f;

        private int pulseTicks;
        private int elapsedCorrosionTicks;
        private List<BodyPartRecord> targetParts = new List<BodyPartRecord>();

        //首次附着时锁定最多三个可受蚀外部部位。
        public override void PostAdd(DamageInfo? dinfo)
        {
            base.PostAdd(dinfo);
            SelectInitialTargetParts();
        }

        //按固定间隔缓慢推进已锁定部位的酸蚀损伤。
        public override void TickInterval(int delta)
        {
            base.TickInterval(delta);
            if (pawn.Dead)
                return;

            pulseTicks += delta;
            if (pulseTicks < PulseIntervalTicks)
                return;

            int steps = pulseTicks / PulseIntervalTicks;
            pulseTicks %= PulseIntervalTicks;
            elapsedCorrosionTicks = Mathf.Min(2500, elapsedCorrosionTicks + steps * PulseIntervalTicks);
            CorrodeLockedParts();
        }

        //筛选最多三个非缺失、外部且非骨骼/非内脏的身体部位。
        private void SelectInitialTargetParts()
        {
            targetParts.Clear();
            List<BodyPartRecord> candidates = pawn.health.hediffSet.GetNotMissingParts()
                .Where(IsValidAcidTarget)
                .InRandomOrder()
                .Take(MaxCorrodedParts)
                .ToList();
            targetParts.AddRange(candidates);
        }

        //按当前腐蚀进度为已锁定部位累加酸蚀伤，保留至少一成部位生命值。
        private void CorrodeLockedParts()
        {
            if (targetParts == null || targetParts.Count == 0)
            {
                SelectInitialTargetParts();
                if (targetParts.Count == 0)
                    return;
            }

            float progress = Mathf.Clamp01(elapsedCorrosionTicks / FullRampTicks);
            for (int i = targetParts.Count - 1; i >= 0; i--)
            {
                BodyPartRecord part = targetParts[i];
                if (part == null || pawn.health.hediffSet.PartIsMissing(part) || !IsValidAcidTarget(part))
                {
                    targetParts.RemoveAt(i);
                    continue;
                }

                float maxHealth = part.def.GetMaxHealth(pawn);
                float currentHealth = pawn.health.hediffSet.GetPartHealth(part);
                float existingDamage = pawn.health.hediffSet.hediffs
                    .Where(hediff => hediff.def == MunoBiotechDefOf.Muno_AcidBurn && hediff.Part == part)
                    .Sum(hediff => hediff.Severity);
                float ceiling = maxHealth * 0.9f * progress;
                float amount = Mathf.Min(ceiling - existingDamage, currentHealth - maxHealth * 0.1f);
                if (amount <= 0.01f)
                    continue;

                Hediff injury = HediffMaker.MakeHediff(MunoBiotechDefOf.Muno_AcidBurn, pawn, part);
                injury.Severity = amount;
                injury.sourceHediffDef = def;
                pawn.health.AddHediff(injury);
            }
        }

        //排除内脏、骨骼与固态义体，只保留外部软组织部位。
        private bool IsValidAcidTarget(BodyPartRecord part)
        {
            if (part == null || part.depth != BodyPartDepth.Outside || part.coverageAbs <= 0f)
                return false;
            if (part.def.IsSolid(part, pawn.health.hediffSet.hediffs))
                return false;
            return pawn.health.hediffSet.GetPartHealth(part) > part.def.GetMaxHealth(pawn) * 0.1f;
        }

        //保存腐蚀计时与锁定的受蚀部位。
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pulseTicks, "pulseTicks");
            Scribe_Values.Look(ref elapsedCorrosionTicks, "elapsedCorrosionTicks");
            Scribe_Collections.Look(ref targetParts, "targetParts", LookMode.BodyPart);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && targetParts == null)
                targetParts = new List<BodyPartRecord>();
        }
    }
}
