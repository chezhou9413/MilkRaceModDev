using MunoRaceLib.MunoDefRef;
using MunoRaceLib.MunoGenes;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp;

//让乳源质增幅退回较低阶段，药瓶由原版使用组件消耗。
public sealed class CompUseEffect_ReduceGalactogen : CompUseEffect
{
    //剥离反应会强制恢复超巨量增幅，此时使用药水没有效果。
    public override AcceptanceReport CanBeUsedBy(Pawn p)
    {
        if (!GalactogenCapabilityUtility.HasGalactogen(p) || p.GetComp<ThingComp_Galactogen>() == null)
            return "只有拥有乳源质能力者才能使用此药水。";
        if (p.health.hediffSet.HasHediff(MunoDefDataRef.Muno_TentacleWithdrawal))
            return "失控触手甲剥离期间无法降低乳源质增幅。";
        if (!p.health.hediffSet.HasHediff(MunoDefDataRef.Muno_GalactogenEnhancement))
            return "没有可降低的乳源质增幅。";
        return true;
    }

    //最低阶段退回无增幅状态，容量和恢复速率立即重算。
    public override void DoEffect(Pawn usedBy)
    {
        base.DoEffect(usedBy);
        Hediff enhancement = usedBy.health.hediffSet.GetFirstHediffOfDef(MunoDefDataRef.Muno_GalactogenEnhancement);
        int stage = enhancement.CurStageIndex - ((CompProperties_ReduceGalactogen)props).stagesToRemove;
        if (stage < 0)
            usedBy.health.RemoveHediff(enhancement);
        else
            enhancement.Severity = enhancement.def.stages[stage].minSeverity;
        usedBy.GetComp<ThingComp_Galactogen>().RefreshLimits();
    }
}
