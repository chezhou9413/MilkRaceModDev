using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoGenes
{
    //实现植物营养适应基因：允许直接食用干草，素食与植物营养 ×1.8，肉类与尸体营养 ×0.9。
    public static class MunoPlantNutritionUtility
    {
        //判断物品是否属于肉类或尸体食物。
        public static bool IsMeatFood(Thing food)
        {
            if (food?.def?.ingestible == null)
            {
                return false;
            }

            if (food is Corpse || (food.def.ingestible.foodType & (FoodTypeFlags.Meat | FoodTypeFlags.Corpse)) != 0)
            {
                return true;
            }

            return FoodUtility.GetFoodKind(food) == FoodKind.Meat;
        }

        //判断物品是否属于干草、植物或纯素食食物。
        public static bool IsPlantOrVegetarianFood(Thing food)
        {
            if (food?.def?.ingestible == null || IsMeatFood(food))
            {
                return false;
            }

            if (food.def == ThingDefOf.Hay)
            {
                return true;
            }

            FoodTypeFlags plantFlags = FoodTypeFlags.VegetableOrFruit | FoodTypeFlags.Plant | FoodTypeFlags.Seed | FoodTypeFlags.Fungus;
            if ((food.def.ingestible.foodType & plantFlags) != 0)
            {
                return true;
            }

            return FoodUtility.GetFoodKind(food) == FoodKind.NonMeat
                && !food.def.IsAnimalProduct
                && !food.def.IsDrug;
        }
    }

    //放行植物营养适应基因携带者食用干草的适口性检查。
    [HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.FoodIsSuitable))]
    public static class Patch_FoodUtility_FoodIsSuitable_PlantNutrition
    {
        //非婴儿期的植物营养适应基因携带者可将干草作为可食食物。
        public static void Postfix(Pawn p, ThingDef food, ref bool __result)
        {
            if (!__result && food == ThingDefOf.Hay && p?.needs?.food != null
                && !p.DevelopmentalStage.Baby()
                && GalactogenCapabilityUtility.HasPlantNutrition(p))
            {
                __result = true;
            }
        }
    }

    //为植物营养适应基因携带者补齐右键食用干草的交互选项。
    [HarmonyPatch(typeof(FloatMenuOptionProvider_Ingest), "GetSingleOptionFor")]
    public static class Patch_FloatMenuIngest_Hay_PlantNutrition
    {
        //原生右键菜单因 RaceProps.CanEverEat 拦截干草时，为基因携带者补上手动进食选项。
        public static void Postfix(Thing clickedThing, FloatMenuContext context, ref FloatMenuOption __result)
        {
            if (__result != null || clickedThing == null || clickedThing.def != ThingDefOf.Hay || !clickedThing.IngestibleNow)
            {
                return;
            }

            Pawn pawn = context?.FirstSelectedPawn;
            if (pawn == null || pawn.needs?.food == null || pawn.DevelopmentalStage.Baby()
                || !GalactogenCapabilityUtility.HasPlantNutrition(pawn))
            {
                return;
            }

            string label = "ConsumeThing".Translate(clickedThing.LabelShort, clickedThing);
            if (!pawn.CanReach(clickedThing, PathEndMode.OnCell, Danger.Deadly))
            {
                __result = new FloatMenuOption(label + ": " + "NoPath".Translate().CapitalizeFirst(), null);
                return;
            }

            if (!pawn.CanReserve(clickedThing))
            {
                __result = new FloatMenuOption(label + ": " + "Reserved".Translate().CapitalizeFirst(), null);
                return;
            }

            __result = FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, delegate
            {
                clickedThing.SetForbidden(false);
                Job job = JobMaker.MakeJob(JobDefOf.Ingest, clickedThing);
                job.count = FoodUtility.WillIngestStackCountOf(pawn, clickedThing.def, FoodUtility.NutritionForEater(pawn, clickedThing));
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }), pawn, clickedThing);
        }
    }

    //按植物营养适应基因规则缩放素食与肉类的实际进食营养值。
    [HarmonyPatch(typeof(FoodUtility), nameof(FoodUtility.NutritionForEater))]
    public static class Patch_FoodUtility_NutritionForEater_PlantNutrition
    {
        //干草及纯素食营养 ×1.8，肉类及尸体营养 ×0.9。
        public static void Postfix(Pawn eater, Thing food, ref float __result)
        {
            if (__result <= 0f || eater == null || food == null || !GalactogenCapabilityUtility.HasPlantNutrition(eater))
            {
                return;
            }

            if (MunoPlantNutritionUtility.IsPlantOrVegetarianFood(food))
            {
                __result *= 1.8f;
            }
            else if (MunoPlantNutritionUtility.IsMeatFood(food))
            {
                __result *= 0.9f;
            }
        }
    }
}
