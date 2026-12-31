using HarmonyLib;
using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.Patch;

//原版按整条升级链扣点，许可界面却只标记直接前置，三级补给会重新开放第一级。
[HarmonyPatch(typeof(PermitsCardUtility), "PermitUnlocked")]
internal static class Patch_MunoPermitUnlocked
{
    //只补齐缪诺许可的第二级前置，不改变角色实际持有的许可。
    private static void Postfix(RoyalTitlePermitDef permit, Pawn pawn, ref bool __result)
    {
        if (__result || permit.faction != MunoDefDataRef.MunoColony_Faction) return;
        foreach (FactionPermit held in pawn.royalty.AllFactionPermits)
        {
            if (held.Faction == PermitsCardUtility.selectedFaction && held.Permit.prerequisite?.prerequisite == permit)
            {
                __result = true;
                return;
            }
        }
    }
}
