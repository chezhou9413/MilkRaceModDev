using HarmonyLib;
using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch
{
    //电击近战武器命中体型小于 1.5 的目标后累加电击麻痹效果。
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PostApplyDamage))]
    public static class Patch_Pawn_PostApplyDamage_ShockMelee
    {
        //检查伤害来源武器是否带有电击麻痹配置，并对合格目标叠加麻痹进度。
        public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
        {
            if (__instance == null || __instance.Dead || totalDamageDealt <= 0f || dinfo.Weapon == null)
            {
                return;
            }

            CompProperties_MunoShockMelee shockProps = dinfo.Weapon.GetCompProperties<CompProperties_MunoShockMelee>();
            if (shockProps == null || __instance.BodySize >= shockProps.maxTargetBodySize)
            {
                return;
            }

            Hediff_MunoElectricParalysis hediff = __instance.health.hediffSet.GetFirstHediffOfDef(MunoDefDataRef.Muno_ElectricParalysis) as Hediff_MunoElectricParalysis;
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(MunoDefDataRef.Muno_ElectricParalysis, __instance) as Hediff_MunoElectricParalysis;
                if (hediff == null)
                {
                    return;
                }

                hediff.Severity = 0f;
                __instance.health.AddHediff(hediff);
            }

            bool wasFull = hediff.IsFullParalysis;
            hediff.AddParalysis(shockProps.paralysisPerHit, shockProps.fullParalysisTicks);
            if (__instance.Spawned && __instance.Map != null)
            {
                FleckMaker.ThrowMicroSparks(__instance.DrawPos, __instance.Map);
                if (!wasFull && hediff.IsFullParalysis)
                {
                    MoteMaker.ThrowText(__instance.DrawPos, __instance.Map, "完全麻痹", UnityEngine.Color.cyan);
                }
            }
        }
    }
}
