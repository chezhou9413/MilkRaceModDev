using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace MunoRaceLib.Patch;

//仅在生成武器指令时允许玩家操控无监管者的触手个体。
[HarmonyPatch(typeof(VerbTracker), "CreateVerbTargetCommand")]
internal static class Patch_TentacleWeaponCommand
{
    //从机械体分支放行受控触手，保留原版或 Fortified 提供的控制权检查。
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var matcher = new CodeMatcher(instructions).MatchEndForward(
            CodeMatch.Calls(AccessTools.PropertyGetter(typeof(RaceProperties), nameof(RaceProperties.IsMechanoid))),
            new CodeMatch(i => i.opcode == OpCodes.Brfalse || i.opcode == OpCodes.Brfalse_S));
        if (matcher.IsInvalid)
        {
            Log.Warning("[缪诺] 未找到武器指令的机械体分支，未应用触手武器控制补丁。");
            return matcher.InstructionEnumeration();
        }

        //沿用非机械体的跳转目标，继续检查战斗能力、征召状态和装备限制。
        var nextCheck = matcher.Operand;
        return matcher.Advance(1)
            .Insert(new CodeInstruction(OpCodes.Ldarg_2),
                CodeInstruction.Call(typeof(Patch_TentacleWeaponCommand), nameof(CanControlTentacle)),
                new CodeInstruction(OpCodes.Brtrue, nextCheck))
            .InstructionEnumeration();
    }

    //触手沿用征召时的玩家控制权，不加入机械师编组。
    private static bool CanControlTentacle(Verb verb)
    {
        Pawn mech = verb.CasterPawn;
        return Patch_MunoTentacleMechDraftable.IsPlayerTentacleMech(mech) && mech.IsColonyMechPlayerControlled && !mech.Downed;
    }
}
