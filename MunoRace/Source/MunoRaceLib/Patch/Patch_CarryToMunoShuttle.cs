using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MunoRaceLib.MunoWorld;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch;

//原版右键搬运只搜索帝国穿梭机，缪诺指定的乘员应送往对应的接收机。
[HarmonyPatch(typeof(FloatMenuOptionProvider_CarryToShuttle), "GetSingleOptionFor")]
internal static class Patch_CarryToMunoShuttle
{
    //只替换查找机型的步骤，沿用原版的可达性、搬运能力和装载检查。
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchStartForward(CodeMatch.LoadsField(AccessTools.Field(typeof(ThingDefOf), nameof(ThingDefOf.Shuttle))))
            .ThrowIfInvalid("未找到搬运菜单中的穿梭机定义。")
            .Advance(1)
            .Insert(new CodeInstruction(OpCodes.Ldarg_1), CodeInstruction.Call(typeof(Patch_CarryToMunoShuttle), nameof(ShuttleForPawn)))
            .InstructionEnumeration();
    }

    //同一地图可以同时停放帝国接送机、缪诺接送机和玩家自建机。
    private static ThingDef ShuttleForPawn(ThingDef original, Pawn pawn)
    {
        foreach (Thing shuttle in pawn.Map.listerThings.ThingsOfDef(MunoShuttle.Def))
        {
            if (shuttle.TryGetComp<CompShuttle>().IsRequired(pawn))
                return MunoShuttle.Def;
        }
        return original;
    }
}
