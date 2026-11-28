using Verse;

namespace MunoRaceLib.MunoComp
{
    public class CompProperties_TentacleArmorData : CompProperties
    {
        public CompProperties_TentacleArmorData()
        {
            compClass = typeof(Comp_TentacleArmorData);
        }
    }

    //记录狂乱触手甲当前绑定穿戴者的累计穿着时长与依赖状态。
    public class Comp_TentacleArmorData : ThingComp
    {
        public Pawn boundWearer;
        public int wornTicks;
        public bool dependencyTriggered;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref boundWearer, "boundWearer");
            Scribe_Values.Look(ref wornTicks, "wornTicks", 0);
            Scribe_Values.Look(ref dependencyTriggered, "dependencyTriggered", false);
        }
    }
}
