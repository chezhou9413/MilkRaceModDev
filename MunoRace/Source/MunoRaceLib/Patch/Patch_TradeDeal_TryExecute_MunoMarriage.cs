using HarmonyLib;
using MunoRaceLib.MunoWorld;
using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using Verse;

namespace MunoRaceLib.Patch
{
    //监听玩家贩卖或赠礼移交和亲公主，并触发缪诺外交惩罚。
    [HarmonyPatch]
    public static class Patch_TradeDeal_TryExecute_MunoMarriage
    {
        //在交易或赠礼执行前记录将被玩家移交的和亲公主。
        [HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.TryExecute))]
        [HarmonyPrefix]
        public static void PrefixTrade(TradeDeal __instance, ref List<Pawn> __state)
        {
            __state = new List<Pawn>();
            List<Tradeable> tradeables = __instance.AllTradeables;
            for (int i = 0; i < tradeables.Count; i++)
            {
                Tradeable tradeable = tradeables[i];
                if (tradeable.ActionToDo != TradeAction.PlayerSells)
                {
                    continue;
                }

                for (int j = 0; j < tradeable.thingsColony.Count; j++)
                {
                    Pawn pawn = tradeable.thingsColony[j] as Pawn;
                    if (MunoMarriageDiplomacyService.IsTrackedPrincess(pawn))
                    {
                        __state.Add(pawn);
                    }
                }
            }
        }

        //在交易或满好感赠礼成功后对离开玩家派系的和亲公主应用惩罚。
        [HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.TryExecute))]
        [HarmonyPostfix]
        public static void PostfixTrade(bool __result, bool actuallyTraded, List<Pawn> __state)
        {
            if (!__result || __state == null || __state.Count == 0)
            {
                return;
            }

            for (int i = 0; i < __state.Count; i++)
            {
                Pawn princess = __state[i];
                if (princess == null)
                {
                    continue;
                }

                if (actuallyTraded || princess.Faction != Faction.OfPlayer || princess.Destroyed)
                {
                    MunoMarriageDiplomacyService.TryApplyAbusePenalty(princess, "被贩卖给商人");
                }
            }
        }

        //在运输舱空投赠礼执行前检查是否包含和亲公主。
        [HarmonyPatch(typeof(FactionGiftUtility), nameof(FactionGiftUtility.GiveGift), new[] { typeof(List<ActiveTransporterInfo>), typeof(Settlement) })]
        [HarmonyPrefix]
        public static void PrefixPodGift(List<ActiveTransporterInfo> pods)
        {
            if (pods == null)
            {
                return;
            }

            for (int i = 0; i < pods.Count; i++)
            {
                ThingOwner container = pods[i]?.innerContainer;
                if (container == null)
                {
                    continue;
                }

                for (int j = 0; j < container.Count; j++)
                {
                    Pawn pawn = container[j] as Pawn;
                    if (MunoMarriageDiplomacyService.IsTrackedPrincess(pawn))
                    {
                        MunoMarriageDiplomacyService.TryApplyAbusePenalty(pawn, "被通过运输舱赠与他方势力");
                    }
                }
            }
        }
    }
}
