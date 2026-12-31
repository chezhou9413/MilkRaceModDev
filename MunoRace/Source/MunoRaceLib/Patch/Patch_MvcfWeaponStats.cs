using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MunoRaceLib.MunoComp;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch;

//横扫和榴弹由技能单独调用，不参与 MVCF 的多射击模式统计。
internal static class Patch_MvcfWeaponStats
{
    private static readonly bool FrameworkActive =
        ModLister.GetActiveModWithIdentifier("OskarPotocki.VanillaFactionsExpanded.Core", ignorePostfix: true) != null;

    //普通版和 CE 版共用同一副技能，主射击类型和射程可以不同。
    private static bool HasAbilityVerb(ThingDef def)
    {
        var verbs = def.Verbs;
        return verbs.Count == 2 && (verbs[1].verbClass == typeof(Verb_MunoLaserSweep)
            || verbs[1].verbClass == typeof(Verb_MunoStrategicGrenade));
    }

    //保留原版主射击的属性条目，避免把连射次数当作射程并重复列出精度。
    [HarmonyPatch]
    private static class InfoCard
    {
        private static readonly MethodInfo ReplaceStats = FrameworkActive
            ? AccessTools.Method("MVCF.PatchSets.PatchSet_InfoCard:ReplaceVerbStatDisplay",
                new[] { typeof(IEnumerable<StatDrawEntry>), typeof(StatRequest), typeof(ThingDef), typeof(List<VerbProperties>) })
            : null;

        //只在 MVCF 提供对应统计入口时安装。
        private static bool Prepare() => ReplaceStats?.ReturnType == typeof(IEnumerable<StatDrawEntry>);

        //定位 MVCF 对物品信息页的替换方法。
        private static MethodBase TargetMethod() => ReplaceStats;

        //原方法的第三个参数名为 __instance，按位置读取以免与 Harmony 特殊参数冲突。
        private static bool Prefix(IEnumerable<StatDrawEntry> __0, ThingDef __2, ref IEnumerable<StatDrawEntry> __result)
        {
            if (!HasAbilityVerb(__2)) return true;
            __result = __0;
            return false;
        }
    }

    //实际射击也沿用武器的精度和冷却，保留品质与加强模块的修正。
    [HarmonyPatch]
    private static class BaseValue
    {
        private static readonly MethodInfo GetBaseValue = FrameworkActive
            ? AccessTools.Method("MVCF.Utilities.VerbStatsUtility:GetBaseValue",
                new[] { typeof(VerbProperties), typeof(StatDef), typeof(ThingDef) })
            : null;

        //只匹配以空值表示不覆盖武器属性的接口。
        private static bool Prepare() => GetBaseValue?.ReturnType == typeof(float?);

        //定位 MVCF 为单个射击动作指定基础值的方法。
        private static MethodBase TargetMethod() => GetBaseValue;

        //返回与 MVCF 处理单射击模式武器时相同的结果。
        private static bool Prefix(ThingDef __2, ref float? __result)
        {
            if (!HasAbilityVerb(__2)) return true;
            __result = null;
            return false;
        }
    }
}
