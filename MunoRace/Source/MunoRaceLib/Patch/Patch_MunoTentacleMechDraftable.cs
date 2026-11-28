using HarmonyLib;
using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch
{
    //放行狂乱触手甲生成的机械触手个体在无机械师监管下的征召与全图操控权限。
    public static class Patch_MunoTentacleMechDraftable
    {
        //判断目标是否为玩家派系的狂乱触手个体机械体。
        public static bool IsPlayerTentacleMech(Pawn pawn)
        {
            return pawn != null
                && !pawn.Dead
                && pawn.Faction == Faction.OfPlayer
                && pawn.kindDef == MunoDefDataRef.Muno_Mech_Tentacles;
        }
    }

    //让玩家所属的触手个体被视为受控殖民地机械体。
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.IsColonyMechPlayerControlled), MethodType.Getter)]
    public static class Patch_Pawn_IsColonyMechPlayerControlled_Tentacle
    {
        //在原生判定未通过时为存活且已生成的触手个体开启控制权。
        public static void Postfix(Pawn __instance, ref bool __result)
        {
            if (!__result && __instance.Spawned && __instance.MentalStateDef == null
                && Patch_MunoTentacleMechDraftable.IsPlayerTentacleMech(__instance))
            {
                __result = true;
            }
        }
    }

    //为无机械师编组的触手个体显示征召按钮。
    [HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.ShowDraftGizmo), MethodType.Getter)]
    public static class Patch_DraftController_ShowDraftGizmo_Tentacle
    {
        //触手个体不依赖控制编组，始终允许展示征召指令。
        public static void Postfix(Pawn_DraftController __instance, ref bool __result)
        {
            if (!__result && Patch_MunoTentacleMechDraftable.IsPlayerTentacleMech(__instance.pawn))
            {
                __result = true;
            }
        }
    }

    //放行无机械师带宽归属的触手个体征召检查。
    [HarmonyPatch(typeof(MechanitorUtility), nameof(MechanitorUtility.CanDraftMech))]
    public static class Patch_MechanitorUtility_CanDraftMech_Tentacle
    {
        //玩家触手个体无需监管者即可直接征召。
        public static void Postfix(Pawn mech, ref AcceptanceReport __result)
        {
            if (!__result.Accepted && Patch_MunoTentacleMechDraftable.IsPlayerTentacleMech(mech))
            {
                __result = true;
            }
        }
    }

    //解除触手个体的机械师指挥范围限制，允许全地图移动与攻击指定。
    [HarmonyPatch(typeof(MechanitorUtility), nameof(MechanitorUtility.InMechanitorCommandRange))]
    public static class Patch_MechanitorUtility_InCommandRange_Tentacle
    {
        //玩家触手个体可在当前地图任意位置执行玩家指令。
        public static void Postfix(Pawn mech, ref bool __result)
        {
            if (!__result && Patch_MunoTentacleMechDraftable.IsPlayerTentacleMech(mech))
            {
                __result = true;
            }
        }
    }
}
