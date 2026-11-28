using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp
{
    public class HediffCompProperties_TentacleArmorMemory : HediffCompProperties
    {
        public ThoughtDef thoughtDef;

        public HediffCompProperties_TentacleArmorMemory()
        {
            compClass = typeof(HediffComp_TentacleArmorMemory);
        }
    }

    public class HediffComp_TentacleArmorMemory : HediffComp
    {
        private HediffCompProperties_TentacleArmorMemory Props => (HediffCompProperties_TentacleArmorMemory)props;

        public override void CompPostPostAdd(DamageInfo? dinfo)
        {
            base.CompPostPostAdd(dinfo);
            TryGainMemory();
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (parent.pawn.IsHashIntervalTick(600))
            {
                TryGainMemory();
            }
        }

        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();
            if (Props.thoughtDef != null && parent.pawn?.needs?.mood?.thoughts?.memories != null)
            {
                parent.pawn.needs.mood.thoughts.memories.RemoveMemoriesOfDef(Props.thoughtDef);
            }
        }

        private void TryGainMemory()
        {
            if (Props.thoughtDef == null || parent.pawn?.needs?.mood?.thoughts?.memories == null)
            {
                return;
            }

            parent.pawn.needs.mood.thoughts.memories.TryGainMemory(Props.thoughtDef);
        }
    }

    public class HediffCompProperties_ForceEnhancement : HediffCompProperties
    {
        public float minimumSeverity = 4f;

        public HediffCompProperties_ForceEnhancement()
        {
            compClass = typeof(HediffComp_ForceEnhancement);
        }
    }

    //在戒断期间强制将乳源质增幅拉升至指定等级，戒断解除时还原受影响前的状态。
    public class HediffComp_ForceEnhancement : HediffComp
    {
        private bool addedByWithdrawal;
        private float previousSeverity = -1f;
        private bool capturedOriginal;

        private HediffCompProperties_ForceEnhancement Props => (HediffCompProperties_ForceEnhancement)props;

        public override void CompPostPostAdd(DamageInfo? dinfo)
        {
            base.CompPostPostAdd(dinfo);
            CaptureOriginalState();
            EnsureEnhancement();
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (parent.pawn.IsHashIntervalTick(600))
            {
                EnsureEnhancement();
            }
        }

        //戒断解除时恢复原本的增幅等级或移除戒断新增的超巨量增幅。
        public override void CompPostPostRemoved()
        {
            base.CompPostPostRemoved();
            if (!capturedOriginal || parent.pawn?.health?.hediffSet == null)
            {
                return;
            }

            Hediff enhancement = parent.pawn.health.hediffSet.GetFirstHediffOfDef(MunoDefDataRef.Muno_GalactogenEnhancement);
            if (enhancement == null)
            {
                return;
            }

            if (addedByWithdrawal)
            {
                parent.pawn.health.RemoveHediff(enhancement);
            }
            else if (previousSeverity >= 0f)
            {
                enhancement.Severity = previousSeverity;
            }
        }

        //记录强制拉升前的增幅状态，避免还原时误伤原有的合法强化。
        private void CaptureOriginalState()
        {
            if (capturedOriginal || parent.pawn?.health?.hediffSet == null)
            {
                return;
            }

            capturedOriginal = true;
            Hediff existing = parent.pawn.health.hediffSet.GetFirstHediffOfDef(MunoDefDataRef.Muno_GalactogenEnhancement);
            if (existing == null)
            {
                addedByWithdrawal = true;
                previousSeverity = -1f;
            }
            else if (existing.Severity < Props.minimumSeverity)
            {
                addedByWithdrawal = false;
                previousSeverity = existing.Severity;
            }
            else
            {
                addedByWithdrawal = false;
                previousSeverity = -1f;
            }
        }

        private void EnsureEnhancement()
        {
            if (parent.pawn == null)
            {
                return;
            }

            Hediff enhancement = parent.pawn.health.hediffSet.GetFirstHediffOfDef(MunoDefDataRef.Muno_GalactogenEnhancement);
            if (enhancement == null)
            {
                enhancement = parent.pawn.health.AddHediff(MunoDefDataRef.Muno_GalactogenEnhancement);
            }

            if (enhancement != null && enhancement.Severity < Props.minimumSeverity)
            {
                enhancement.Severity = Props.minimumSeverity;
            }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref addedByWithdrawal, "addedByWithdrawal", false);
            Scribe_Values.Look(ref previousSeverity, "previousSeverity", -1f);
            Scribe_Values.Look(ref capturedOriginal, "capturedOriginal", false);
        }
    }
}
