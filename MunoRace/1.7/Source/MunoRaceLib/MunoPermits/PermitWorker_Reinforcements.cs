using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoPermits;

//保留原版援军的外交提示、温度检查和选点流程，只在派队时计算编制。
public sealed class PermitWorker_Reinforcements : RoyalTitlePermitWorker_CallAid
{
    private static readonly AccessTools.FieldRef<RoyalTitlePermitWorker_CallAid, Faction> CalledFaction =
        AccessTools.FieldRefAccess<RoyalTitlePermitWorker_CallAid, Faction>("calledFaction");

    //同一次支援统一选用一种装备，避免改写所有角色共用的许可定义。
    public override void OrderForceTarget(LocalTargetInfo target)
    {
        var aid = (MunoRoyalAid)def.royalAid;
        Faction faction = CalledFaction(this);
        var parms = new IncidentParms
        {
            target = map,
            faction = faction,
            raidArrivalModeForQuickMilitaryAid = true,
            spawnCenter = target.Cell,
            biocodeApparelChance = 1f,
            biocodeWeaponsChance = 1f,
            pawnKind = aid.alternatePawnKind != null && Rand.Chance(aid.alternateChance)
                ? aid.alternatePawnKind : aid.pawnKindDef,
            pawnCount = aid.pawnCount + Mathf.RoundToInt(aid.additionalPawnsByWealth.Evaluate(ColonyWealth()))
        };
        if (!IncidentDefOf.RaidFriendly.Worker.TryExecute(parms))
        {
            Messages.Message($"缪诺聚落无法派出{parms.pawnKind.label}，未消耗许可或荣誉。", caller, MessageTypeDefOf.RejectInput);
            return;
        }
        faction.lastMilitaryAidRequestTick = Find.TickManager.TicksGame;
        aid.Complete(caller, faction, def, free);
    }

    //远征时也按自家基地的财富计算，排除目标据点的财物。
    private static float ColonyWealth()
    {
        float wealth = 0f;
        foreach (Map home in Find.Maps)
            if (home.IsPlayerHome) wealth += home.wealthWatcher.WealthTotal;
        return wealth;
    }
}
