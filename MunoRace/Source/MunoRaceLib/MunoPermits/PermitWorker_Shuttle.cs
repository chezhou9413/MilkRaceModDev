using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoPermits;

//复用原版穿梭机许可菜单和远行队接送，地图选点使用缪诺机型的机身和舱门。
public sealed class PermitWorker_Shuttle : RoyalTitlePermitWorker_CallShuttle
{
    private static readonly AccessTools.FieldRef<RoyalTitlePermitWorker_CallShuttle, Faction> CalledFaction =
        AccessTools.FieldRefAccess<RoyalTitlePermitWorker_CallShuttle, Faction>("calledFaction");

    private MunoRoyalAid Aid => (MunoRoyalAid)def.royalAid;
    private ThingDef Shuttle => Aid.shipDef.shipThing;

    //按即将交付的机型检查地形和障碍物。
    public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
    {
        if (!target.IsValid || !CanHitTarget(target)) return false;
        AcceptanceReport report = ShuttleCanLandHere(target, map, Shuttle);
        if (!report.Accepted && showMessages)
            Messages.Message(report.Reason, new LookTargets(target.Cell, map), MessageTypeDefOf.RejectInput, false);
        return report.Accepted;
    }

    //让占地预览和实际降落方向保持一致。
    public override void DrawHighlight(LocalTargetInfo target)
    {
        GenDraw.DrawRadiusRing(caller.Position, RangeClamped, Color.white);
        if (target.IsValid) DrawShuttleGhost(target, map, Shuttle, Shuttle.defaultPlacingRot);
    }

    //沿用原版不可降落的鼠标提示。
    public override void OnGUI(LocalTargetInfo target)
    {
        if (!ValidateTarget(target, false)) GenUI.DrawMouseAttachment(TexCommand.CannotShoot);
    }

    //接送机完成一次运输后离场，玩家机交付后留在地图上。
    public override void OrderForceTarget(LocalTargetInfo target)
    {
        if (!caller.Spawned) return;
        TransportShip ship = TransportShipMaker.MakeTransportShip(Aid.shipDef, null);
        ship.shipThing.Rotation = Shuttle.defaultPlacingRot;
        if (ship.def.playerShuttle)
        {
            ship.shipThing.SetFaction(Faction.OfPlayer);
            ship.shipThing.TryGetComp<CompRefuelable>().Refuel(Aid.initialFuel);
        }
        else
        {
            ship.ShuttleComp.permitShuttle = true;
            ship.ShuttleComp.acceptChildren = true;
        }
        ship.ArriveAt(target.Cell, map.Parent);
        if (!ship.def.playerShuttle)
            ship.AddJobs(ShipJobDefOf.WaitForever, ShipJobDefOf.Unload_Destination, ShipJobDefOf.FlyAway);
        Aid.Complete(caller, CalledFaction(this), def, free);
    }
}
