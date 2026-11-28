using HarmonyLib;
using MunoRaceLib.MunoGenes;
using MunoRaceLib.Tool;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch
{
    //在具备乳源质能力的 Pawn 躯干受到有效伤害后按概率生成乳汁污物。
    [HarmonyPatch(typeof(Pawn), "PostApplyDamage")]
    public static class Patch_Pawn_PostApplyDamage
    {
        //在伤害结算完成后检查乳源质能力、躯干受伤、乳源质余量和触发概率。
        public static void Postfix(Pawn __instance, DamageInfo dinfo, float totalDamageDealt)
        {
            if (!GalactogenCapabilityUtility.HasGalactogen(__instance)) return;
            var comp = __instance.GetComp<MunoComp.ThingComp_Galactogen>();
            if (comp == null || comp.CurrentGalactogen <= comp.MinGalactogen) return;
            if (totalDamageDealt <= 0f) return;
            if (dinfo.HitPart == null || dinfo.HitPart.def != BodyPartDefOf.Torso) return;
            if (Rand.Value < 0.5f)
            {
                FilthGalactogenTool.SpawnFilthGalactogen(__instance);
            }
        }
    }
}
