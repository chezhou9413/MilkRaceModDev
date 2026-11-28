using MunoRaceLib.MunoGenes;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //食用乳源质浓浆后为拥有乳源质能力者补充对应点数的乳源质。
    public class IngestionOutcomeDoer_RestoreGalactogen : IngestionOutcomeDoer
    {
        public float amount = 75f;

        protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
        {
            if (pawn == null || ingestedCount <= 0 || !GalactogenCapabilityUtility.HasGalactogen(pawn))
            {
                return;
            }

            ThingComp_Galactogen comp = pawn.GetComp<ThingComp_Galactogen>();
            if (comp == null)
            {
                return;
            }

            comp.RefreshLimits();
            comp.updateGalactogen(amount * ingestedCount);
        }
    }
}
