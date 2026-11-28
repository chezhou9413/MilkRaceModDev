using MunoRaceLib.MunoGenes;
using RimWorld;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //管理重武器与乳源质供能服装的联动校验及自动汲取充能。
    public static class GalactogenWeaponLinkUtility
    {
        private const float SiphonPerInterval = 5f;

        public const string MissingLinkApparelReason = "需要穿戴乳源质供能服装（汲取内衬、挤奶器、储存罐或缪诺动力甲）";

        //检查穿戴者是否装备了支持乳源质供能联动的特殊服装。
        public static bool HasLinkApparel(Pawn pawn)
        {
            if (pawn?.apparel == null)
            {
                return false;
            }

            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                if (apparel.GetComp<Comp_GalactogenExtractor>() != null
                    || apparel.GetComp<Comp_GalactogenStorageArmor>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        //定期从穿戴联动服装且具备乳源质能力的使用者体内汲取乳源质，为手中的重武器自动充能。
        public static void TickWeaponAutoSiphon(Pawn pawn, ThingComp_Galactogen galComp)
        {
            if (pawn == null || galComp == null || pawn.Dead || !pawn.Spawned)
            {
                return;
            }

            Comp_GalactogenStorageWeapon weaponComp = pawn.equipment?.Primary?.GetComp<Comp_GalactogenStorageWeapon>();
            if (weaponComp == null || !weaponComp.AutoDrawFromWearer || weaponComp.SlotFull)
            {
                return;
            }

            float available = galComp.CurrentGalactogen - galComp.MinGalactogen;
            if (available <= 0f || !GalactogenCapabilityUtility.HasGalactogen(pawn) || !HasLinkApparel(pawn))
            {
                return;
            }

            float missingForFull = (weaponComp.SlotCapacity - weaponComp.SlotCount) * weaponComp.GalactogenPerCharge - weaponComp.DrawnGalactogen;
            if (missingForFull <= 0f)
            {
                return;
            }

            float draw = Mathf.Min(SiphonPerInterval, Mathf.Min(available, missingForFull));
            float actual = galComp.ReMoveAutoGalactogen(draw);
            if (actual > 0f)
            {
                weaponComp.AddDrawnGalactogen(actual);
            }
        }
    }
}
