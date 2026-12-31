using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoWorld;

//缪诺派系的接送机共用同一套降落检查和等候流程。
internal static class MunoShuttle
{
    internal static ThingDef Def => MunoDefDataRef.Muno_Ship_Shuttle.shipThing;

    //按实际机身和舱门位置选择落点，保留各类委托原有的搜索范围。
    internal static bool TryFindLandingCell(Map map, IntVec3 near, int radius, out IntVec3 cell)
    {
        return DropCellFinder.TryFindShipLandingArea(map, out cell, out _) && CanLandHere(cell, map)
            || CellFinder.TryFindRandomCellNear(near, map, radius, c => CanLandHere(c, map), out cell);
    }

    //指定机型，避免按帝国穿梭机的横向占地判断。
    internal static bool CanLandHere(IntVec3 cell, Map map)
    {
        return RoyalTitlePermitWorker_CallShuttle.ShuttleCanLandHere(cell, map, Def).Accepted;
    }

    //由原版运输船生成入场天降物，落地后等待所属流程确认交接并通知起飞。
    internal static TransportShip ArriveAndWait(Thing shuttle, Map map, IntVec3 cell)
    {
        TransportShip ship = TransportShipMaker.MakeTransportShip(MunoDefDataRef.Muno_Ship_Shuttle, null, shuttle);
        ship.ArriveAt(cell, map.Parent);
        var wait = (ShipJob_WaitForever)ShipJobMaker.MakeShipJob(ShipJobDefOf.WaitForever);
        wait.leaveImmediatelyWhenSatisfied = false;
        wait.showGizmos = false;
        ship.AddJob(wait);
        return ship;
    }
}
