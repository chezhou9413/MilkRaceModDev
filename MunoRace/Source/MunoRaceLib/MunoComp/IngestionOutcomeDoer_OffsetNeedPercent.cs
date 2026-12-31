using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp;

//按需求条的百分比恢复，避免原版药效按体型折算后缪诺只能恢复约14%休息度。
public sealed class IngestionOutcomeDoer_OffsetNeedPercent : IngestionOutcomeDoer_OffsetNeed
{
    //沿用原版需要类型、数值和物品信息栏。
    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (pawn.needs != null && pawn.needs.TryGetNeed(need, out var target))
            target.CurLevelPercentage += offset * ingestedCount;
    }
}
