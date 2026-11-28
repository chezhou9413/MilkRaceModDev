using HarmonyLib;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoBiotech.Health
{
    //在医疗泡沫附着期间，将每个出血伤口的流血速率降低两级。
    [HarmonyPatch]
    public static class Patch_MunoMedicalFoamBleeding
    {
        private const float TwoBleedTierReduction = 0.4f;

        //降低普通伤口的单伤口流血速率。
        [HarmonyPatch(typeof(Hediff_Injury), nameof(Hediff_Injury.BleedRate), MethodType.Getter)]
        [HarmonyPostfix]
        public static void PostfixInjuryBleedRate(Hediff_Injury __instance, ref float __result)
        {
            ApplyMedicalFoamReduction(__instance?.pawn, ref __result);
        }

        //降低新断肢伤口的单伤口流血速率。
        [HarmonyPatch(typeof(Hediff_MissingPart), nameof(Hediff_MissingPart.BleedRate), MethodType.Getter)]
        [HarmonyPostfix]
        public static void PostfixMissingPartBleedRate(Hediff_MissingPart __instance, ref float __result)
        {
            ApplyMedicalFoamReduction(__instance?.pawn, ref __result);
        }

        //若角色附着医疗泡沫，则按两级流血刻度削减单个伤口的流血值。
        private static void ApplyMedicalFoamReduction(Pawn pawn, ref float bleedRate)
        {
            if (bleedRate <= 0f || pawn?.health?.hediffSet == null)
                return;
            if (!pawn.health.hediffSet.HasHediff(MunoBiotechDefOf.Muno_MedicalFoamCoating))
                return;
            bleedRate = Mathf.Max(0f, bleedRate - TwoBleedTierReduction);
        }
    }
}
