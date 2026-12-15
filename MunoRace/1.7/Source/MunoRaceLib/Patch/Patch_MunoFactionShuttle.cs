using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MunoRaceLib.MunoDefRef;
using MunoRaceLib.MunoWorld;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;

namespace MunoRaceLib.Patch;

//原版任务可通过代码或任务节点派机，只替换由缪诺派出的普通接送机。
[HarmonyPatch]
internal static class Patch_MunoFactionShuttle
{
    //保留任务明确指定的特殊机型。
    [HarmonyPrefix]
    [HarmonyPatch(typeof(QuestGen_Shuttle), nameof(QuestGen_Shuttle.GenerateShuttle))]
    private static void SelectShuttle(Faction owningFaction, ref ThingDef shuttleDef)
    {
        if (owningFaction?.def == MunoDefDataRef.MunoColony_Faction && (shuttleDef == null || shuttleDef == ThingDefOf.Shuttle))
            shuttleDef = MunoShuttle.Def;
    }

    //任务节点直接创建机体，不经过 GenerateShuttle。
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(QuestNode_GenerateShuttle), "RunInt")]
    private static IEnumerable<CodeInstruction> SelectNodeShuttle(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchStartForward(CodeMatch.LoadsField(AccessTools.Field(typeof(ThingDefOf), nameof(ThingDefOf.Shuttle))))
            .ThrowIfInvalid("未找到任务节点中的穿梭机定义。")
            .Advance(1)
            .Insert(new CodeInstruction(OpCodes.Ldarg_0), CodeInstruction.Call(typeof(Patch_MunoFactionShuttle), nameof(ShuttleForNode)))
            .InstructionEnumeration();
    }

    //用任务指定的所有者选型，不改变乘员条件和任务标签。
    private static ThingDef ShuttleForNode(ThingDef original, QuestNode_GenerateShuttle node)
    {
        return node.owningFaction.GetValue(QuestGen.slate)?.def == MunoDefDataRef.MunoColony_Faction
            ? MunoShuttle.Def : original;
    }

    //原版任务另行指定运输船，需让它使用缪诺机体配套的入场和离场定义。
    [HarmonyPrefix]
    [HarmonyPatch(typeof(TransportShipMaker), nameof(TransportShipMaker.MakeTransportShip))]
    private static void SelectTransportShip(ref TransportShipDef def, Thing shipThing)
    {
        if (def == TransportShipDefOf.Ship_Shuttle && shipThing?.def == MunoShuttle.Def)
            def = MunoDefDataRef.Muno_Ship_Shuttle;
    }

    //通用接送任务可能只指定地图或乘员，原版此时按帝国机型选址。
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ShipJob_Arrive), nameof(ShipJob_Arrive.TryStart))]
    private static void SelectLandingCell(ShipJob_Arrive __instance)
    {
        if (__instance.transportShip?.def != MunoDefDataRef.Muno_Ship_Shuttle || __instance.cell.IsValid)
            return;

        Map map = __instance.mapOfPawn?.MapHeld ?? __instance.mapParent?.Map;
        if (map?.Parent is PocketMapParent pocket)
            map = pocket.sourceMap;
        map ??= Find.AnyPlayerHomeMap;
        if (map == null) return;

        if (MunoShuttle.TryFindLandingCell(map, map.Center, 40, out IntVec3 cell)
            || CellFinder.TryFindRandomCell(map, c => MunoShuttle.CanLandHere(c, map), out cell))
            __instance.cell = cell;
        else
            Log.Warning("缪诺穿梭机未找到能容纳机身和舱门的空地，原版任务将自行处理降落。");
    }
}
