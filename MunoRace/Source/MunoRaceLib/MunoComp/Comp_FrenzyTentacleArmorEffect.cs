using MunoRaceLib.MunoDefRef;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //定义狂乱触手甲的被动强化、主动内衬、依赖与次级个体参数。
    public class CompProperties_FrenzyTentacleArmorEffect : CompProperties
    {
        public const int ActiveBioLiningDurationTicks = 10000;

        public HediffDef passiveNerveHediff;
        public HediffDef activeBioLiningHediff;
        public HediffDef withdrawalHediff;
        public PawnKindDef minionPawnKind;
        public int minionSpawnCount = 4;
        public int dependencyTicks = 180000;
        public int passiveRepairPerHour = 8;

        //初始化狂乱触手甲效果组件的绑定类型。
        public CompProperties_FrenzyTentacleArmorEffect()
        {
            compClass = typeof(Comp_FrenzyTentacleArmorEffect);
        }
    }

    //维护狂乱触手甲的强化、依赖、解锁、自修复与主动技能按钮。
    public class Comp_FrenzyTentacleArmorEffect : ThingComp, IArmorGizmoProvider
    {
        private CompProperties_FrenzyTentacleArmorEffect Props
        {
            get { return (CompProperties_FrenzyTentacleArmorEffect)props; }
        }

        private Comp_TentacleArmorData Data
        {
            get { return parent.TryGetComp<Comp_TentacleArmorData>(); }
        }

        //在装备穿上时绑定穿戴者、补上被动强化并清除戒断。
        public override void Notify_Equipped(Pawn pawn)
        {
            base.Notify_Equipped(pawn);
            if (Data != null && Data.boundWearer != pawn)
            {
                Data.boundWearer = pawn;
                Data.wornTicks = 0;
                Data.dependencyTriggered = false;
            }

            if (HasGalactogenForPassive(pawn))
            {
                EnsureBoundHediff(pawn, Props.passiveNerveHediff, true);
            }
            RemoveWithdrawal(pawn);
        }

        //在装备脱下时移除装备效果，并在已形成依赖时施加戒断。
        public override void Notify_Unequipped(Pawn pawn)
        {
            base.Notify_Unequipped(pawn);
            RemoveBoundHediff(pawn, Props.passiveNerveHediff);
            RemoveBoundHediff(pawn, Props.activeBioLiningHediff);

            if (Data != null && Data.boundWearer == pawn && Data.dependencyTriggered)
            {
                EnsureBoundHediff(pawn, Props.withdrawalHediff, false);
            }
        }

        //在穿戴期间独立维护被动强化、依赖计时与每小时耐久修复。
        public override void CompTick()
        {
            base.CompTick();
            Pawn wearer = (parent as Apparel)?.Wearer;
            if (wearer == null)
            {
                return;
            }

            if (parent.IsHashIntervalTick(2500))
            {
                RepairDurability();
            }

            if (!parent.IsHashIntervalTick(60))
            {
                return;
            }

            if (HasGalactogenForPassive(wearer))
            {
                EnsureBoundHediff(wearer, Props.passiveNerveHediff, true);
            }
            NormalizeActiveBioLining(wearer);
            HandleDependency(wearer);
        }

        //校验穿戴者是否拥有大于下限的乳源质。
        private static bool HasGalactogenForPassive(Pawn pawn)
        {
            ThingComp_Galactogen galComp = pawn?.GetComp<ThingComp_Galactogen>();
            return galComp != null && galComp.CurrentGalactogen > galComp.MinGalactogen;
        }

        //生成分化次级个体、激活生物内衬与解除触手锁定按钮。
        public IEnumerable<Gizmo> GetArmorGizmos(Pawn pawn, Comp_GalactogenStorageArmor storageComp)
        {
            bool canSpawn = pawn.Spawned && pawn.Map != null && !pawn.Dead && !pawn.Downed;
            bool hasEnough = storageComp != null && GalactogenStorageUtility.HasEnough(pawn, storageComp, 1);
            yield return new Command_Action
            {
                defaultLabel = "分化次级个体",
                defaultDesc = "消耗槽内 1 个乳源质浓浆，生成 " + Props.minionSpawnCount + " 个触手个体协助作战。",
                icon = ContentFinder<Texture2D>.Get("UI/Commands/Attack", true),
                Disabled = !canSpawn || !hasEnough,
                disabledReason = !canSpawn ? "当前状态无法分化" : "装甲浓浆槽与储存罐均不足",
                action = delegate
                {
                    if (storageComp != null && storageComp.TryConsumeForAbility(pawn, 1))
                    {
                        SpawnMinions(pawn);
                    }
                }
            };

            bool bioActive = Props.activeBioLiningHediff != null && pawn.health.hediffSet.GetFirstHediffOfDef(Props.activeBioLiningHediff) != null;
            string label = TentacleArmorGizmoUtility.BuildTimedLabel(pawn, Props.activeBioLiningHediff, "激活生物内衬(狂乱)");
            string desc = "主动技能：消耗槽内 1 个乳源质浓浆，4 小时内提升利器/钝器防护各 40%，心情 +18，意识 +15%。";
            string remainingTime = TentacleArmorGizmoUtility.GetRemainingTimeText(pawn, Props.activeBioLiningHediff);
            if (!remainingTime.NullOrEmpty())
            {
                desc += "\n当前剩余时间: " + remainingTime;
            }

            yield return new Command_Action
            {
                defaultLabel = label,
                defaultDesc = desc,
                icon = ContentFinder<Texture2D>.Get("UI/Commands/DesirePower", true),
                Disabled = bioActive || !hasEnough || pawn.Downed,
                disabledReason = pawn.Downed ? "小人已倒下" : (bioActive ? "生物内衬生效中" : "装甲浓浆槽与储存罐均不足"),
                action = delegate
                {
                    if (storageComp != null && storageComp.TryConsumeForAbility(pawn, 1))
                    {
                        ActivateTimedHediff(pawn, Props.activeBioLiningHediff, CompProperties_FrenzyTentacleArmorEffect.ActiveBioLiningDurationTicks);
                    }
                }
            };

            if (IsAnyFrenzyPieceLocked(pawn))
            {
                bool hasDependency = Data != null && Data.boundWearer == pawn && Data.dependencyTriggered;
                yield return new Command_Action
                {
                    defaultLabel = "解除触手锁定",
                    defaultDesc = hasDependency
                        ? "解除狂乱触手甲与头部的穿戴锁定以允许脱下。警告：已形成强制依赖，脱下将触发剧烈戒断！"
                        : "解除狂乱触手甲与头部的穿戴锁定，允许正常脱下装备。",
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel", true),
                    action = delegate { UnlockFrenzySet(pawn); }
                };
            }
        }

        //检查穿戴者身上的狂乱触手甲或头部是否仍处于锁定状态。
        private bool IsAnyFrenzyPieceLocked(Pawn pawn)
        {
            if (pawn?.apparel == null)
            {
                return false;
            }

            Apparel armor = parent as Apparel;
            if (armor != null && pawn.apparel.IsLocked(armor))
            {
                return true;
            }

            foreach (Apparel item in pawn.apparel.WornApparel)
            {
                if (item.def == MunoDefDataRef.MunoRace_Apparel_TentaclefrenzyarmorHead && pawn.apparel.IsLocked(item))
                {
                    return true;
                }
            }

            return false;
        }

        //解除狂乱触手甲本体及配套头部的锁定状态。
        private void UnlockFrenzySet(Pawn pawn)
        {
            if (pawn?.apparel == null)
            {
                return;
            }

            Apparel armor = parent as Apparel;
            if (armor != null && pawn.apparel.IsLocked(armor))
            {
                pawn.apparel.Unlock(armor);
            }

            foreach (Apparel item in pawn.apparel.WornApparel)
            {
                if (item.def == MunoDefDataRef.MunoRace_Apparel_TentaclefrenzyarmorHead && pawn.apparel.IsLocked(item))
                {
                    pawn.apparel.Unlock(item);
                }
            }

            Messages.Message(pawn.LabelShort + " 的狂乱触手甲已解除穿戴锁定。", pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        //记录当前穿戴者的累计穿着时长，达到阈值后标记强制依赖。
        private void HandleDependency(Pawn wearer)
        {
            if (Data == null)
            {
                return;
            }

            if (Data.boundWearer != wearer)
            {
                Data.boundWearer = wearer;
                Data.wornTicks = 0;
                Data.dependencyTriggered = false;
            }

            Data.wornTicks += 60;
            if (!Data.dependencyTriggered && Data.wornTicks >= Props.dependencyTicks)
            {
                Data.dependencyTriggered = true;
                Messages.Message(wearer.LabelShort + " 已对失控触手甲产生强制依赖。", wearer, MessageTypeDefOf.NegativeEvent);
            }
        }

        //创建限时生效的狂乱生物内衬效果。
        private void ActivateTimedHediff(Pawn pawn, HediffDef hediffDef, int durationTicks)
        {
            Hediff hediff = EnsureBoundHediff(pawn, hediffDef, true);
            if (hediff == null)
            {
                return;
            }

            HediffComp_Disappears disappears = hediff.TryGetComp<HediffComp_Disappears>();
            if (disappears != null)
            {
                disappears.ticksToDisappear = durationTicks;
            }
        }

        //修正狂乱内衬的持续时间，防止异常叠加出超时长效果。
        private void NormalizeActiveBioLining(Pawn pawn)
        {
            if (Props.activeBioLiningHediff == null)
            {
                return;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(Props.activeBioLiningHediff);
            if (hediff == null)
            {
                return;
            }

            HediffComp_Disappears disappears = hediff.TryGetComp<HediffComp_Disappears>();
            if (disappears == null)
            {
                pawn.health.RemoveHediff(hediff);
                return;
            }

            if (disappears.ticksToDisappear > CompProperties_FrenzyTentacleArmorEffect.ActiveBioLiningDurationTicks)
            {
                disappears.ticksToDisappear = CompProperties_FrenzyTentacleArmorEffect.ActiveBioLiningDurationTicks;
            }
        }

        //在穿戴者附近生成受控的触手次级个体，并为其附加限定寿命。
        private void SpawnMinions(Pawn pawn)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead)
            {
                return;
            }

            for (int i = 0; i < Props.minionSpawnCount; i++)
            {
                PawnKindDef kindDef = Props.minionPawnKind ?? MunoDefDataRef.Muno_Mech_Tentacles;
                Pawn generated = PawnGenerator.GeneratePawn(kindDef, Faction.OfPlayer ?? pawn.Faction);
                if (Faction.OfPlayer != null && generated.Faction != Faction.OfPlayer)
                {
                    generated.SetFaction(Faction.OfPlayer);
                }

                IntVec3 spawnCell = pawn.Position;
                CellFinder.TryFindRandomCellNear(pawn.Position, pawn.Map, 3,
                    c => c.InBounds(pawn.Map) && c.Standable(pawn.Map) && !c.Fogged(pawn.Map), out spawnCell);
                GenSpawn.Spawn(generated, spawnCell, pawn.Map);
                FleckMaker.ThrowDustPuff(spawnCell.ToVector3Shifted(), pawn.Map, 1.2f);

                if (MunoDefDataRef.Muno_TentacleMinionLifetime != null)
                {
                    Hediff lifetime = generated.health.AddHediff(MunoDefDataRef.Muno_TentacleMinionLifetime);
                    HediffComp_Disappears disappears = lifetime?.TryGetComp<HediffComp_Disappears>();
                    if (disappears != null)
                    {
                        disappears.ticksToDisappear = 15000;
                    }
                }
            }
        }

        //每小时按配置为狂乱触手甲执行被动自我修复。
        private void RepairDurability()
        {
            if (parent.HitPoints < parent.MaxHitPoints)
            {
                parent.HitPoints = Mathf.Min(parent.MaxHitPoints, parent.HitPoints + Props.passiveRepairPerHour);
            }
        }

        //清除目标小人身上的狂乱触手甲戒断效果。
        private void RemoveWithdrawal(Pawn pawn)
        {
            if (Props.withdrawalHediff == null)
            {
                return;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(Props.withdrawalHediff);
            if (hediff != null)
            {
                pawn.health.RemoveHediff(hediff);
            }
        }

        //确保目标小人拥有指定 Hediff，并在需要时绑定当前装备以支持随脱卸移除。
        private Hediff EnsureBoundHediff(Pawn pawn, HediffDef hediffDef, bool bindToApparel)
        {
            if (hediffDef == null)
            {
                return null;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
            if (hediff == null)
            {
                hediff = pawn.health.AddHediff(hediffDef, pawn.health.hediffSet.GetNotMissingParts().FirstOrFallback(r => r.def == BodyPartDefOf.Torso));
            }

            if (bindToApparel)
            {
                HediffComp_RemoveIfApparelDropped removeComp = hediff?.TryGetComp<HediffComp_RemoveIfApparelDropped>();
                if (removeComp != null)
                {
                    removeComp.wornApparel = (Apparel)parent;
                }
            }

            return hediff;
        }

        //从目标小人身上移除指定 Hediff。
        private void RemoveBoundHediff(Pawn pawn, HediffDef hediffDef)
        {
            if (hediffDef == null)
            {
                return;
            }

            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
            if (hediff != null)
            {
                pawn.health.RemoveHediff(hediff);
            }
        }
    }
}
