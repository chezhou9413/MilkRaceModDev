using MunoRaceLib.MunoGenes;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //统一处理武器、装甲自身浓浆槽、共享备用槽与重武器自动汲取之间的查询、填充和消耗顺序。
    public static class GalactogenStorageUtility
    {
        //返回武器技能不可用时的明确提示（区分未穿供能服装与充能不足）。
        public static string GetWeaponUnavailableReason(Pawn pawn, Comp_GalactogenStorageWeapon primary, string insufficientMessage)
        {
            if (primary != null && primary.AutoDrawFromWearer && !GalactogenWeaponLinkUtility.HasLinkApparel(pawn))
            {
                return GalactogenWeaponLinkUtility.MissingLinkApparelReason;
            }

            return insufficientMessage;
        }

        //返回武器自身槽、共享备用槽及自动汲取模式下角色体内乳源质合计是否足够。
        public static bool HasEnough(Pawn pawn, Comp_GalactogenStorageWeapon primary, int amount)
        {
            if (primary != null && primary.AutoDrawFromWearer)
            {
                if (!GalactogenWeaponLinkUtility.HasLinkApparel(pawn))
                {
                    return false;
                }

                int total = CountAvailable(pawn, primary.SlotCount, null);
                ThingComp_Galactogen galComp = GalactogenCapabilityUtility.HasGalactogen(pawn)
                    ? pawn?.GetComp<ThingComp_Galactogen>()
                    : null;
                float directPool = primary.DrawnGalactogen + (galComp != null ? Mathf.Max(0f, galComp.CurrentGalactogen - galComp.MinGalactogen) : 0f);
                total += Mathf.FloorToInt(directPool / primary.GalactogenPerCharge);
                return total >= amount;
            }

            return CountAvailable(pawn, primary?.SlotCount ?? 0, null) >= amount;
        }

        //返回装甲自身槽与所有共享备用槽合计是否足够支付指定消耗。
        public static bool HasEnough(Pawn pawn, Comp_GalactogenStorageArmor primary, int amount)
        {
            return CountAvailable(pawn, primary?.SlotCount ?? 0, primary) >= amount;
        }

        //优先消耗武器自身槽，再扣共享备用槽；自动汲取武器不足时直接从使用者体内汲取乳源质。
        public static bool TryConsume(Pawn pawn, Comp_GalactogenStorageWeapon primary, int amount, string failureMessage)
        {
            if (primary != null && primary.AutoDrawFromWearer && !GalactogenWeaponLinkUtility.HasLinkApparel(pawn))
            {
                Reject(pawn, GalactogenWeaponLinkUtility.MissingLinkApparelReason);
                return false;
            }

            if (!HasEnough(pawn, primary, amount))
            {
                Reject(pawn, failureMessage);
                return false;
            }

            int remaining = amount - (primary?.RemoveSlots(amount) ?? 0);
            if (remaining > 0)
            {
                remaining -= ConsumeSharedReserve(pawn, null, remaining);
            }

            if (remaining > 0 && primary != null && primary.AutoDrawFromWearer)
            {
                float neededGalactogen = remaining * primary.GalactogenPerCharge;
                neededGalactogen -= primary.ConsumeDrawnGalactogen(neededGalactogen);
                if (neededGalactogen > 0f && GalactogenCapabilityUtility.HasGalactogen(pawn))
                {
                    pawn?.GetComp<ThingComp_Galactogen>()?.ReMoveAutoGalactogen(neededGalactogen);
                }
            }

            return true;
        }

        //优先消耗装甲自身槽，不足部分再从共享备用槽扣除。
        public static bool TryConsume(Pawn pawn, Comp_GalactogenStorageArmor primary, int amount, string failureMessage)
        {
            if (!HasEnough(pawn, primary, amount))
            {
                Reject(pawn, failureMessage);
                return false;
            }

            int remaining = amount - (primary?.RemoveSlots(amount) ?? 0);
            ConsumeSharedReserve(pawn, primary, remaining);
            return true;
        }

        //把自动生产的浓浆优先装入共享储存罐，并返回实际装入数量。
        public static int AddToSharedReserve(Pawn pawn, int amount)
        {
            int remaining = amount;
            foreach (Comp_GalactogenStorageArmor reserve in SharedReserves(pawn))
            {
                remaining -= reserve.AddSlot(remaining);
                if (remaining <= 0)
                {
                    break;
                }
            }

            return amount - remaining;
        }

        //从共享储存罐移除指定数量，用于自动产出事务失败时恢复原状态。
        public static int RemoveFromSharedReserve(Pawn pawn, int amount)
        {
            return ConsumeSharedReserve(pawn, null, amount);
        }

        //按非共享装甲优先、储存罐最后的顺序返回下一件需要装填的穿戴装备。
        public static Comp_GalactogenStorageArmor FindNextRefuelableApparelStorage(Pawn pawn)
        {
            if (pawn?.apparel == null)
            {
                return null;
            }

            Comp_GalactogenStorageArmor reserve = null;
            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                Comp_GalactogenStorageArmor comp = apparel.GetComp<Comp_GalactogenStorageArmor>();
                if (comp == null || comp.SlotFull)
                {
                    continue;
                }

                if (!comp.IsSharedReserve)
                {
                    return comp;
                }

                reserve = reserve ?? comp;
            }

            return reserve;
        }

        //计算自身槽与共享备用槽的合计可用数量，并避免把同一储存罐重复计数。
        private static int CountAvailable(Pawn pawn, int primaryCount, Comp_GalactogenStorageArmor excludedReserve)
        {
            int total = primaryCount;
            foreach (Comp_GalactogenStorageArmor reserve in SharedReserves(pawn))
            {
                if (reserve != excludedReserve)
                {
                    total += reserve.SlotCount;
                }
            }

            return total;
        }

        //从共享备用槽中依次扣除指定数量并返回实际扣除量。
        private static int ConsumeSharedReserve(Pawn pawn, Comp_GalactogenStorageArmor excludedReserve, int amount)
        {
            int remaining = amount;
            foreach (Comp_GalactogenStorageArmor reserve in SharedReserves(pawn))
            {
                if (reserve == excludedReserve)
                {
                    continue;
                }

                remaining -= reserve.RemoveSlots(remaining);
                if (remaining <= 0)
                {
                    break;
                }
            }

            return amount - remaining;
        }

        //枚举当前穿戴的所有共享备用储存罐组件。
        private static IEnumerable<Comp_GalactogenStorageArmor> SharedReserves(Pawn pawn)
        {
            if (pawn?.apparel == null)
            {
                yield break;
            }

            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                Comp_GalactogenStorageArmor comp = apparel.GetComp<Comp_GalactogenStorageArmor>();
                if (comp != null && comp.IsSharedReserve)
                {
                    yield return comp;
                }
            }
        }

        //当资源不足时向玩家输出统一的拒绝提示。
        private static void Reject(Pawn pawn, string message)
        {
            if (!message.NullOrEmpty())
            {
                Messages.Message(message, pawn, MessageTypeDefOf.RejectInput, false);
            }
        }
    }
}
