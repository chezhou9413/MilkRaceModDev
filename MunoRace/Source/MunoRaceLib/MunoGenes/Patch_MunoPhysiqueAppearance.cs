using HarmonyLib;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoGenes
{
    //让跨种族携带缪诺体质基因的角色呈现缪诺体型贴图。
    [HarmonyPatch(typeof(PawnRenderNode_Body), nameof(PawnRenderNode_Body.GraphicFor))]
    public static class Patch_PawnRenderNode_Body_MunoPhysique
    {
        private const string MunoBodyPath = "AlienRace/MunoRace/body/Naked";

        //仅替换非纯种缪诺且未干枯的人形角色身体贴图。
        public static void Postfix(PawnRenderNode_Body __instance, Pawn pawn, ref Graphic __result)
        {
            if (__result == null || pawn == null || !pawn.RaceProps.Humanlike
                || GalactogenCapabilityUtility.IsPureMunoRace(pawn)
                || !GalactogenCapabilityUtility.HasPhysique(pawn)
                || pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Dessicated)
            {
                return;
            }

            Shader shader = __instance.ShaderFor(pawn);
            if (shader == null)
            {
                return;
            }

            __result = GraphicDatabase.Get<Graphic_Multi>(MunoBodyPath, shader, Vector2.one, __instance.ColorFor(pawn));
        }
    }

    //让跨种族携带缪诺体质基因的角色呈现缪诺头部贴图。
    [HarmonyPatch(typeof(PawnRenderNode_Head), nameof(PawnRenderNode_Head.GraphicFor))]
    public static class Patch_PawnRenderNode_Head_MunoPhysique
    {
        private const string MunoHeadPath = "AlienRace/MunoRace/head/head";

        //仅替换非纯种缪诺且有头部、未干枯的人形角色头部贴图。
        public static void Postfix(PawnRenderNode_Head __instance, Pawn pawn, ref Graphic __result)
        {
            if (__result == null || pawn == null || !pawn.RaceProps.Humanlike
                || GalactogenCapabilityUtility.IsPureMunoRace(pawn)
                || !GalactogenCapabilityUtility.HasPhysique(pawn)
                || !pawn.health.hediffSet.HasHead
                || pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Dessicated)
            {
                return;
            }

            Shader shader = __instance.ShaderFor(pawn);
            if (shader == null)
            {
                return;
            }

            __result = GraphicDatabase.Get<Graphic_Multi>(MunoHeadPath, shader, Vector2.one, __instance.ColorFor(pawn));
        }
    }
}
