using HarmonyLib;
using MunoRaceLib.MunoWorld;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch
{
    //监听玩家对和亲公主摘取器官的即时与延迟致死行为。
    [HarmonyPatch]
    public static class Patch_Recipe_RemoveBodyPart_MunoMarriage
    {
        //在手术前记录本次手术是否属于摘取自然器官。
        [HarmonyPatch(typeof(Recipe_RemoveBodyPart), nameof(Recipe_RemoveBodyPart.ApplyOnPawn))]
        [HarmonyPrefix]
        public static void Prefix(Pawn pawn, BodyPartRecord part, ref bool __state)
        {
            __state = MunoMarriageDiplomacyService.IsTrackedPrincess(pawn)
                && part != null
                && HealthUtility.PartRemovalIntent(pawn, part) == BodyPartRemovalIntent.Harvest;
        }

        //在手术后登记摘取器官记录，若当场死亡则立即触发虐待惩罚。
        [HarmonyPatch(typeof(Recipe_RemoveBodyPart), nameof(Recipe_RemoveBodyPart.ApplyOnPawn))]
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn, bool __state)
        {
            if (!__state || pawn == null)
            {
                return;
            }

            MunoMarriageDiplomacyService.MarkOrganHarvested(pawn);
            if (pawn.Dead)
            {
                MunoMarriageDiplomacyService.TryApplyAbusePenalty(pawn, "死于器官摘取");
            }
        }

        //在和亲公主死亡时检查是否因近期器官摘取失血或感染致死。
        [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
        [HarmonyPostfix]
        public static void PostfixKill(Pawn __instance, DamageInfo? dinfo, Hediff exactCulprit)
        {
            if (__instance != null && __instance.Dead)
            {
                MunoMarriageDiplomacyService.TryApplyDelayedOrganHarvestDeath(__instance, dinfo, exactCulprit);
            }
        }
    }
}
