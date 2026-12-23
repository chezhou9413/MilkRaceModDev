using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoDefRef;
using MunoRaceLib.Tool;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoJobDriver
{
    //按穿戴者选择的汲取模式产出缪诺乳或乳源质浓浆。
    public class JobDriver_AutoExtractGalactogen : JobDriver
    {
        private const int MilkDurationTicks = 150;
        private const int SlurryDurationTicks = 200;

        //根据当前 JobDef 返回本次工作的自动汲取模式。
        private GalactogenAutoCollectMode Mode
        {
            get
            {
                return job.def == MunoDefDataRef.JobDef_AutoExtractConcentratedMulacte
                    ? GalactogenAutoCollectMode.ConcentratedSlurry
                    : GalactogenAutoCollectMode.Milk;
            }
        }

        //自动汲取只操作执行者自身，不需要占用地图目标。
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        //生成等待、乳源质视觉效果和最终事务化产出的完整流程。
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => !CanContinueExtraction());

            Toil waitToil = Toils_General.Wait(Mode == GalactogenAutoCollectMode.Milk ? MilkDurationTicks : SlurryDurationTicks);
            waitToil.WithProgressBarToilDelay(TargetIndex.A);
            waitToil.handlingFacing = true;
            waitToil.tickAction = DrawExtractionEffects;
            yield return waitToil;

            yield return Toils_General.Do(CompleteExtraction);
        }

        //判断装备、模式和小人状态是否仍允许当前自动汲取工作继续。
        private bool CanContinueExtraction()
        {
            ThingComp_Galactogen galactogen = pawn.GetComp<ThingComp_Galactogen>();
            return GalactogenExtractionUtility.CanOperate(pawn, galactogen)
                && galactogen.autoCollectMode == Mode;
        }

        //在等待期间生成与原有挤奶流程一致的飞溅和污物表现。
        private void DrawExtractionEffects()
        {
            if (pawn.Map == null)
            {
                return;
            }

            if (pawn.IsHashIntervalTick(5))
            {
                FilthGalactogenTool.SpawnMilkSplatter(pawn.Position.ToVector3Shifted(), pawn.Map, 4);
            }

            if (pawn.IsHashIntervalTick(30) && Rand.Chance(0.4f))
            {
                FilthGalactogenTool.SpawnFilthGalactogen(pawn);
            }
        }

        //完成时按任务锁定数量和剩余资源结算，数量设置变动只影响下一次汲取。
        private void CompleteExtraction()
        {
            ThingComp_Galactogen galactogen = pawn.GetComp<ThingComp_Galactogen>();
            if (galactogen == null || !CanContinueExtraction())
            {
                return;
            }

            int count = Mathf.Min(job.count, GalactogenExtractionUtility.AffordableAmount(galactogen, Mode));
            if (Mode == GalactogenAutoCollectMode.Milk)
            {
                CompleteMilkExtraction(galactogen, count);
                return;
            }

            CompleteSlurryExtraction(galactogen, count);
        }

        //把自动产出的缪诺乳完整加入背包，成功后再扣除对应乳源质并刷新心情。
        private void CompleteMilkExtraction(ThingComp_Galactogen galactogen, int count)
        {
            if (count <= 0)
            {
                return;
            }

            if (!TryAddStacksToInventory(MunoDefDataRef.MunoRace_MunoMilk, count))
            {
                Messages.Message(pawn.LabelShort + "的背包无法接收缪诺乳，自动汲取已取消。", pawn, MessageTypeDefOf.RejectInput);
                return;
            }

            galactogen.ReMoveAutoGalactogen(count);
            MunoMilkingUtility.GiveMilkingMood(pawn);
            Messages.Message(pawn.LabelShort + "自动汲取了 " + count + " 份缪诺乳。", pawn, MessageTypeDefOf.PositiveEvent);
        }

        //浓浆优先补充狂乱触手甲，余量依次送入储存罐和背包。
        private void CompleteSlurryExtraction(ThingComp_Galactogen galactogen, int count)
        {
            if (count <= 0)
            {
                return;
            }

            int remaining = count;
#if RW_1_7
            Comp_GalactogenStorageArmor armor = pawn.apparel.WornApparel
                .Find(item => item.def == MunoDefDataRef.MunoRace_Apparel_Tentaclefrenzyarmor)
                ?.GetComp<Comp_GalactogenStorageArmor>();
            if (armor != null)
                remaining -= armor.AddSlot(count);
#endif
            int stored = remaining > 0 ? GalactogenStorageUtility.AddToSharedReserve(pawn, remaining) : 0;
            int overflow = remaining - stored;
            if (overflow > 0 && !TryAddStacksToInventory(MunoDefDataRef.MunoRace_ConcentratedMulacte, overflow))
            {
#if RW_1_7
                armor?.RemoveSlots(count - remaining);
#endif
                GalactogenStorageUtility.RemoveFromSharedReserve(pawn, stored);
                Messages.Message(pawn.LabelShort + "的背包无法接收乳源质浓浆，自动汲取已取消。", pawn, MessageTypeDefOf.RejectInput);
                return;
            }

            galactogen.ReMoveAutoGalactogen(count * 100f);
            Messages.Message(pawn.LabelShort + "自动汲取了 " + count + " 份乳源质浓浆。", pawn, MessageTypeDefOf.PositiveEvent);
        }

        //将产物合并加入背包，超出可承重上限的溢出部分直接放在脚下避免过载瘫痪。
        private bool TryAddStacksToInventory(ThingDef thingDef, int totalCount)
        {
            if (thingDef == null || pawn.inventory?.innerContainer == null)
            {
                return false;
            }

            float unitMass = thingDef.GetStatValueAbstract(StatDefOf.Mass);
            int maxCarryable = unitMass > 0f
                ? Mathf.FloorToInt(MassUtility.FreeSpace(pawn) / unitMass)
                : totalCount;
            int toInventory = Mathf.Clamp(maxCarryable, 0, totalCount);
            int toDrop = totalCount - toInventory;

            int remainingInventory = toInventory;
            while (remainingInventory > 0)
            {
                Thing thing = ThingMaker.MakeThing(thingDef);
                int stackSize = Mathf.Min(remainingInventory, thingDef.stackLimit);
                thing.stackCount = stackSize;
                if (!pawn.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: true))
                {
                    toDrop += thing.stackCount;
#if RW_1_7
                    toDrop += remainingInventory - stackSize;
#endif
                    thing.Destroy();
                    break;
                }

#if RW_1_7
                //合堆会减少原物品的数量，按合堆前的整批数量结算。
                remainingInventory -= stackSize;
#else
                remainingInventory -= thing.stackCount;
#endif
            }

            if (toDrop > 0 && pawn.Map != null)
            {
                int remainingDrop = toDrop;
                while (remainingDrop > 0)
                {
                    Thing thing = ThingMaker.MakeThing(thingDef);
                    int stackSize = Mathf.Min(remainingDrop, thingDef.stackLimit);
                    thing.stackCount = stackSize;
                    GenPlace.TryPlaceThing(thing, pawn.Position, pawn.Map, ThingPlaceMode.Near);
#if RW_1_7
                    remainingDrop -= stackSize;
#else
                    remainingDrop -= thing.stackCount;
#endif
                }
            }

            return true;
        }
    }
}
