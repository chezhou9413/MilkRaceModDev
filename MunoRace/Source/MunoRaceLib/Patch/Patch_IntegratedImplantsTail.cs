using System.Reflection;
using HarmonyLib;
using Verse;

namespace MunoRaceLib.Patch;

//读档时，生命阶段通知可能早于尾部基因的持有者引用解析。
[HarmonyPatch]
internal static class Patch_IntegratedImplantsTail
{
    private static readonly MethodInfo TailCheck = ModLister.GetActiveModWithIdentifier("lts.i", ignorePostfix: true) == null
        ? null
        : AccessTools.Method("LTS_Implants.Gene_Active_Patch:GetPawnHasTailHediff", new[] { typeof(Pawn) });

    //仅对提供该查询的 Integrated Implants 版本安装补丁。
    private static bool Prepare() => TailCheck?.ReturnType == typeof(bool);

    //只处理植入物缓存查询，避免影响其他模组对基因激活状态的判断。
    private static MethodBase TargetMethod() => TailCheck;

    //角色尚未绑定时保留原有激活状态，不写入临时缓存。
    private static bool Prefix(Pawn __0, ref bool __result)
    {
        if (__0 != null || Scribe.mode != LoadSaveMode.ResolvingCrossRefs) return true;
        __result = false;
        return false;
    }
}
