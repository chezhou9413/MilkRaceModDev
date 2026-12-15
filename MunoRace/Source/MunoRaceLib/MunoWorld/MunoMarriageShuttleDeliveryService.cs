using MunoRaceLib.MunoDefRef;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using System.Collections.Generic;
using Verse;

namespace MunoRaceLib.MunoWorld
{
    //安排缪诺穿梭机运送和亲公主与嫁妆。
    public static class MunoMarriageShuttleDeliveryService
    {
        //在谈判者所在的地图接收和亲公主。
        public static bool TrySpawnPrincessShuttle(Pawn negotiator, Pawn princess, out Thing shuttle, out string failReason)
        {
            return TrySpawnPrincessShuttle(negotiator.Map, negotiator.Position, princess, null, out shuttle, out failReason);
        }

        //将公主与嫁妆装入同一架接送机并安排降落。
        public static bool TrySpawnPrincessShuttle(Map map, IntVec3 near, Pawn princess, List<Thing> dowry, out Thing shuttle, out string failReason)
        {
            shuttle = null;
            failReason = null;
            if (map == null)
            {
                failReason = "没有可用于接收和亲穿梭机的地图。";
                return false;
            }

#if RW_1_7
            if (!MunoShuttle.TryFindLandingCell(map, near, 18, out IntVec3 landingCell)
                && !CellFinderLoose.TryFindRandomNotEdgeCellWith(12, cell => MunoShuttle.CanLandHere(cell, map), map, out landingCell))
#else
            if (!TryFindLandingCell(map, near, out IntVec3 landingCell))
#endif
            {
                failReason = "附近没有可供和亲穿梭机降落的安全区域。";
                return false;
            }

            Faction munoFaction = Find.FactionManager.FirstFactionOfDef(MunoDefDataRef.MunoColony_Faction);
#if RW_1_7
            shuttle = QuestGen_Shuttle.GenerateShuttle(owningFaction: munoFaction, requireColonistCount: 0,
                stayAfterDroppedEverythingOnArrival: true, missionShuttleTarget: map.Parent, missionShuttleHome: map.Parent,
                shuttleDef: MunoShuttle.Def, hideControls: true);
#else
            shuttle = QuestGen_Shuttle.GenerateShuttle(munoFaction, null, null, acceptColonists: false, onlyAcceptColonists: false, onlyAcceptHealthy: false, 0, dropEverythingIfUnsatisfied: false, leaveImmediatelyWhenSatisfied: false, dropEverythingOnArrival: false, stayAfterDroppedEverythingOnArrival: true, map.Parent, map.Parent, -1, ThingDefOf.Shuttle, permitShuttle: false, hideControls: true, allowSlaves: false, requireAllColonistsOnMap: false, acceptColonyPrisoners: false);
#endif
            if (shuttle == null)
            {
                failReason = "未能生成缪诺和亲穿梭机。";
                return false;
            }

            CompTransporter transporter = shuttle.TryGetComp<CompTransporter>();
            CompShuttle shuttleComp = shuttle.TryGetComp<CompShuttle>();
            if (transporter == null || shuttleComp == null)
            {
                shuttle.Destroy();
                failReason = "缪诺和亲穿梭机缺少必要组件。";
                return false;
            }

            if (dowry != null)
            {
                for (int i = dowry.Count - 1; i >= 0; i--)
                {
                    Thing thing = dowry[i];
                    if (thing != null && !thing.Destroyed)
                    {
                        if (!transporter.innerContainer.TryAdd(thing, canMergeWithExistingStacks: true))
                        {
                            failReason = "未能把全部和亲嫁妆载入穿梭机。";
                            shuttle.Destroy(DestroyMode.Vanish);
                            return false;
                        }
                    }
                }
            }

            if (Find.WorldPawns.Contains(princess))
            {
                Find.WorldPawns.RemovePawn(princess);
            }

            if (!transporter.innerContainer.TryAdd(princess))
            {
                if (!Find.WorldPawns.Contains(princess))
                {
                    Find.WorldPawns.PassToWorld(princess, PawnDiscardDecideMode.KeepForever);
                }

                failReason = "未能把和亲公主载入穿梭机。";
                shuttle.Destroy(DestroyMode.Vanish);
                return false;
            }

#if RW_1_7
            MunoShuttle.ArriveAndWait(shuttle, map, landingCell);
#else
            TransportShip transportShip = TransportShipMaker.MakeTransportShip(TransportShipDefOf.Ship_Shuttle, null, shuttle);
            shuttleComp.shipParent = transportShip;
            transportShip.AddJobs(ShipJobDefOf.WaitForever, ShipJobDefOf.FlyAway);
            transportShip.Start();

            Thing skyfaller = SkyfallerMaker.MakeSkyfaller(ThingDefOf.ShuttleIncoming, shuttle);
            if (!GenPlace.TryPlaceThing(skyfaller, landingCell, map, ThingPlaceMode.Near))
            {
                failReason = "未能把缪诺和亲穿梭机放入降落区域。";
                shuttle.Destroy(DestroyMode.Vanish);
                return false;
            }

#endif
            return true;
        }

#if !RW_1_7
        //优先使用着陆信标，再在目标附近与全图范围内寻找安全降落点。
        private static bool TryFindLandingCell(Map map, IntVec3 near, out IntVec3 landingCell)
        {
            if (DropCellFinder.TryFindShipLandingArea(map, out landingCell, out _))
            {
                return true;
            }

            if (CellFinder.TryFindRandomCellNear(near, map, 18, cell => RoyalTitlePermitWorker_CallShuttle.ShuttleCanLandHere(cell, map).Accepted, out landingCell))
            {
                return true;
            }

            return CellFinderLoose.TryFindRandomNotEdgeCellWith(12, cell => RoyalTitlePermitWorker_CallShuttle.ShuttleCanLandHere(cell, map).Accepted, map, out landingCell);
        }
#endif
    }
}
