using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoScenarios
{
    //为剧情开局中的殖民者提供直连缪诺聚落的终端按钮，无需建造通讯台即可触发早期融入结局等聚落事务。
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_Pawn_MunoStoryContacts
    {
        //仅在单选可行动的剧情开局殖民者时显示聚落联络按钮。
        [HarmonyPostfix]
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo gizmo in __result)
            {
                yield return gizmo;
            }

            if (Find.Selector.SingleSelectedThing != __instance
                || !__instance.Spawned
                || !__instance.IsColonistPlayerControlled
                || __instance.Downed)
            {
                yield break;
            }

            MunoStoryComponent story = Current.Game?.GetComponent<MunoStoryComponent>();
            if (story == null || story.mode == MunoStartMode.None)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "联络缪诺聚落",
                defaultDesc = "直接连接缪诺聚落管理员终端，无需通讯台即可办理聚落事务或申请融入聚落。",
                icon = ContentFinder<Texture2D>.Get("UI/MunoLogo"),
                action = () => MunoStoryContacts.Open(__instance)
            };
        }
    }
}
