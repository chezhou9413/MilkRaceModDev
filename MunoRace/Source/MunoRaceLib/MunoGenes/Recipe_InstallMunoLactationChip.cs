using RimWorld;
using Verse;

namespace MunoRaceLib.MunoGenes
{
    //限制缪诺泌乳芯片植入手术仅对具备乳源质能力者开放，支持跨种族基因携带者。
    public class Recipe_InstallMunoLactationChip : Recipe_InstallImplant
    {
        //检查手术对象是否拥有乳源质能力。
        public override bool AvailableOnNow(Thing thing, BodyPartRecord part = null)
        {
            return thing is Pawn pawn
                && GalactogenCapabilityUtility.HasGalactogen(pawn)
                && base.AvailableOnNow(thing, part);
        }
    }
}
