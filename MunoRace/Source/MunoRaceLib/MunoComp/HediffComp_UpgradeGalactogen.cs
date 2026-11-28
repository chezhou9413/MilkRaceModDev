using MunoRaceLib.MunoDefRef;
using MunoRaceLib.MunoGenes;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //使用乳源质强化药水提升角色的乳源质增幅阶段。
    public class HediffComp_UpgradeGalactogen : CompUseEffect
    {
        //使用前提前拦截不具备乳源质能力或已达最高阶段的角色。
        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            if (p == null || !GalactogenCapabilityUtility.HasGalactogen(p) || p.GetComp<ThingComp_Galactogen>() == null)
            {
                return "只有拥有乳源质能力者才能使用此药水。";
            }

            Hediff hediff = p.health.hediffSet.GetFirstHediffOfDef(MunoDefDataRef.Muno_GalactogenEnhancement);
            if (hediff != null && hediff.Severity >= 4.0f)
            {
                return "乳源质增幅已达到最大阶段。";
            }

            return true;
        }

        //逐级提升乳源质增幅阶段，并仅消耗单瓶药水。
        public override void DoEffect(Pawn usedBy)
        {
            ThingComp_Galactogen galComp = GalactogenCapabilityUtility.HasGalactogen(usedBy)
                ? usedBy?.GetComp<ThingComp_Galactogen>()
                : null;
            if (galComp == null)
            {
                Messages.Message("只有拥有乳源质能力者才能使用此药水。", usedBy, MessageTypeDefOf.RejectInput, false);
                return;
            }

            Hediff hediff = usedBy.health.hediffSet.GetFirstHediffOfDef(MunoDefDataRef.Muno_GalactogenEnhancement);
            if (hediff != null && hediff.Severity >= 4.0f)
            {
                Messages.Message("乳源质增幅已达到最大阶段。", usedBy, MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (hediff == null)
            {
                hediff = usedBy.health.AddHediff(MunoDefDataRef.Muno_GalactogenEnhancement);
                hediff.Severity = 0.1f;
            }
            else
            {
                float currentSeverity = hediff.Severity;
                if (currentSeverity < 1.0f) hediff.Severity = 1.0f;
                else if (currentSeverity < 2.0f) hediff.Severity = 2.0f;
                else if (currentSeverity < 3.0f) hediff.Severity = 3.0f;
                else if (currentSeverity < 4.0f) hediff.Severity = 4.0f;
            }

            galComp.RefreshLimits();
            Messages.Message("乳源质能力已强化！", usedBy, MessageTypeDefOf.PositiveEvent, false);
            parent.SplitOff(1).Destroy(DestroyMode.Vanish);
        }
    }
}
