using HarmonyLib;
using MunoRaceLib.MunoDefRef;
using System.Reflection;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch
{
    [HarmonyPatch]
    public static class Patch_PawnApparelTracker_TryDrop
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.TryDrop), new[] { typeof(Apparel), typeof(Apparel).MakeByRefType(), typeof(IntVec3), typeof(bool) });
        }

        public static bool Prefix(Pawn_ApparelTracker __instance, Apparel ap, ref Apparel resultingAp, ref bool __result)
        {
            if (ap == null || __instance?.pawn == null || __instance.pawn.Dead)
            {
                return true;
            }

            if ((ap.def == MunoDefDataRef.MunoRace_Apparel_Tentaclefrenzyarmor || ap.def == MunoDefDataRef.MunoRace_Apparel_TentaclefrenzyarmorHead)
                && __instance.IsLocked(ap))
            {
                Messages.Message("狂乱触手甲当前处于锁定状态，请先解除触手锁定后再脱下。", __instance.pawn, MessageTypeDefOf.RejectInput, false);
                resultingAp = null;
                __result = false;
                return false;
            }

            return true;
        }
    }
}
