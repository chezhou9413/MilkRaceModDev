using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace MunoRaceLib.Patch;

//仅在生成武器指令时允许玩家操控无监管者的触手个体。
[HarmonyPatch(typeof(VerbTracker), "CreateVerbTargetCommand")]
internal static class Patch_TentacleWeaponCommand
{
    //保留原版的征召、战斗能力和装备限制。
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return new CodeMatcher(instructions)
            .MatchStartForward(CodeMatch.Calls(AccessTools.Method(typeof(MechanitorUtility), nameof(MechanitorUtility.EverControllable))))
            .ThrowIfInvalid("未找到武器指令中的机械体控制检查。")
            .SetOperandAndAdvance(AccessTools.Method(typeof(Patch_TentacleWeaponCommand), nameof(CanControlWeapon)))
            .InstructionEnumeration();
    }

    //触手沿用征召时的玩家控制权，不加入机械师编组。
    private static bool CanControlWeapon(Pawn mech)
    {
        return MechanitorUtility.EverControllable(mech)
            || (Patch_MunoTentacleMechDraftable.IsPlayerTentacleMech(mech) && mech.IsColonyMechPlayerControlled && !mech.Downed);
    }
}
