using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MunoRaceLib.MunoPermits;

//复用轨道打击许可的选点和厚岩顶限制，命中后由原版能量光束处理伤害。
public sealed class PermitWorker_OrbitalLaser : RoyalTitlePermitWorker_OrbitalStrike
{
    private static readonly AccessTools.FieldRef<RoyalTitlePermitWorker_OrbitalStrike, Faction> CalledFaction =
        AccessTools.FieldRefAccess<RoyalTitlePermitWorker_OrbitalStrike, Faction>("faction");

    //以光束实际影响半径预览误伤范围。
    public override void DrawHighlight(LocalTargetInfo target)
    {
        GenDraw.DrawRadiusRing(caller.Position, RangeClamped, Color.white);
        if (!target.IsValid) return;
        GenDraw.DrawRadiusRing(target.Cell, PowerBeam.Radius, Color.white);
        GenDraw.DrawTargetHighlight(target);
    }

    //用呼叫者作为伤害来源，光束自行保存持续时间和播放进度。
    public override void OrderForceTarget(LocalTargetInfo target)
    {
        var aid = (MunoRoyalAid)def.royalAid;
        var beam = (PowerBeam)GenSpawn.Spawn(ThingDefOf.PowerBeam, target.Cell, map);
        beam.instigator = caller;
        beam.duration = aid.beamDurationTicks;
        beam.StartStrike();
        SoundDefOf.OrbitalStrike_Ordered.PlayOneShotOnCamera();
        aid.Complete(caller, CalledFaction(this), def, free);
    }
}
