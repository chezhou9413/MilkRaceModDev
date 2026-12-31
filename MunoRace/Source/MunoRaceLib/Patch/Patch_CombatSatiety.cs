using HarmonyLib;
using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch;

//原版在饥饿倍率之后另加增幅和泌乳消耗，战斗奶片生效时也要抵消这部分。
[HarmonyPatch(typeof(Need_Food), nameof(Need_Food.FoodFallPerTickAssumingCategory))]
internal static class Patch_CombatSatiety
{
    //仅在战斗奶片配置为停止消耗时归零，保留其他倍率的原版计算。
    private static void Postfix(Pawn ___pawn, ref float __result)
    {
        if (__result > 0f && ___pawn.health.hediffSet.TryGetHediff(MunoDefDataRef.Muno_CombatSatiety, out var satiety)
            && satiety.CurStage.hungerRateFactor == 0f)
            __result = 0f;
    }
}
