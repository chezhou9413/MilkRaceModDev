using HarmonyLib;
using MunoRaceLib.MunoComp;
using UnityEngine;
using Verse;

namespace MunoRaceLib.Patch
{
    //根据武器已安装的加强模块动态调整连发射击间隔。
    [HarmonyPatch(typeof(Verb), nameof(Verb.TicksBetweenBurstShots), MethodType.Getter)]
    public static class Patch_Verb_MunoWeaponModule
    {
        //对装有影响射速模块（电磁线圈、复进簧）的武器应用连发间隔倍率。
        public static void Postfix(Verb __instance, ref int __result)
        {
            MunoWeaponModuleExtension ext = __instance?.EquipmentSource?.GetComp<Comp_MunoWeaponModule>()?.InstalledExtension;
            if (ext == null || Mathf.Approximately(ext.burstTickFactor, 1f))
            {
                return;
            }

            __result = Mathf.Max(1, Mathf.RoundToInt(__result * ext.burstTickFactor));
        }
    }
}
