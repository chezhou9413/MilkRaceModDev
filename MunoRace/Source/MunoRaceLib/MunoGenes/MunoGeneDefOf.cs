using RimWorld;
using Verse;

namespace MunoRaceLib.MunoGenes
{
    //缓存缪诺 Biotech 基因、基因型与基础乳源质储腺状态的定义引用。
    [DefOf]
    public static class MunoGeneDefOf
    {
        public static GeneDef MunoGene_GalactogenGland;
        public static GeneDef MunoGene_MunoFeatures;
        public static GeneDef MunoGene_MunoPhysique;
        public static GeneDef MunoGene_PlantNutrition;
        public static XenotypeDef Muno_Xenotype;
        public static HediffDef Muno_GalactogenGlandBase;

        //触发原版 DefOf 自动绑定。
        static MunoGeneDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(MunoGeneDefOf));
        }
    }
}
