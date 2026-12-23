using RimWorld;
using System.Linq;
using Verse;

namespace MunoRaceLib.MunoGenes
{
    //统一判断角色是否拥有缪诺乳源质、体质或植物营养基因能力，并同步基础储腺状态。
    public static class GalactogenCapabilityUtility
    {
        //判断角色是否为纯种缪诺种族。
        public static bool IsPureMunoRace(Pawn pawn)
        {
            return pawn?.def != null && pawn.def.defName == "MunoRace";
        }

        //判断角色是否具备乳源质能力（缪诺本体或激活乳源质腺体基因）。
        public static bool HasGalactogen(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }

            if (IsPureMunoRace(pawn))
            {
                return true;
            }

            return pawn.genes != null
                && MunoGeneDefOf.MunoGene_GalactogenGland != null
                && pawn.genes.HasActiveGene(MunoGeneDefOf.MunoGene_GalactogenGland);
        }

        //生理年龄满 13 岁才能收集缪诺乳或浓浆，其他乳源质用途不受影响。
        public static bool CanCollect(Pawn pawn)
        {
#if RW_1_7
            return HasGalactogen(pawn) && pawn.ageTracker.AgeBiologicalYears >= 13;
#else
            return HasGalactogen(pawn);
#endif
        }

        //判断角色是否激活了缪诺体质基因。
        public static bool HasPhysique(Pawn pawn)
        {
            return pawn?.genes != null
                && MunoGeneDefOf.MunoGene_MunoPhysique != null
                && pawn.genes.HasActiveGene(MunoGeneDefOf.MunoGene_MunoPhysique);
        }

        //判断角色是否激活了植物营养适应基因。
        public static bool HasPlantNutrition(Pawn pawn)
        {
            return pawn?.genes != null
                && MunoGeneDefOf.MunoGene_PlantNutrition != null
                && pawn.genes.HasActiveGene(MunoGeneDefOf.MunoGene_PlantNutrition);
        }

        //按角色当前乳源质能力同步躯干上的乳源质储腺基础状态。
        public static void SyncBaseGlandHediff(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.health?.hediffSet == null || MunoGeneDefOf.Muno_GalactogenGlandBase == null)
            {
                return;
            }

            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(MunoGeneDefOf.Muno_GalactogenGlandBase);
            if (HasGalactogen(pawn))
            {
                if (existing == null)
                {
                    BodyPartRecord torso = pawn.health.hediffSet.GetNotMissingParts()
                        .FirstOrDefault(p => p.def == BodyPartDefOf.Torso);
                    pawn.health.AddHediff(MunoGeneDefOf.Muno_GalactogenGlandBase, torso);
                }
            }
            else if (existing != null)
            {
                pawn.health.RemoveHediff(existing);
            }
        }
    }
}
