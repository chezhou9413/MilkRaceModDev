using RimWorld;
using Verse;

namespace MunoRaceLib.MunoPermits;

//沿用原版许可的费用、射程和兵种字段，补充缪诺支援的专用参数。
public sealed class MunoRoyalAid : RoyalAid
{
    public SimpleCurve additionalPawnsByWealth;
    public PawnKindDef alternatePawnKind;
    public float alternateChance;
    public int beamDurationTicks;
    public TransportShipDef shipDef;
    public float initialFuel;

    //支援成功后记录对应派系的冷却，只有提前调用才扣除荣誉。
    internal void Complete(Pawn caller, Faction faction, RoyalTitlePermitDef permit, bool free)
    {
        caller.royalty.GetPermit(permit, faction).Notify_Used();
        if (!free) caller.royalty.TryRemoveFavor(faction, favorCost);
    }
}
