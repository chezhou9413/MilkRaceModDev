using MunoRaceLib.MunoDefRef;
using MunoRaceLib.MunoGenes;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoComp
{
    //定义乳源质组件的基础容量、恢复速度与界面文本配置。
    public class ThingCompProperties_Galactogen : CompProperties
    {
        public float maxGalactogen = 50f;
        public float minGalactogen = 0f;
        public float houseGalactogen = 2f;
        public string GalactogenUIName;
        public string GalactogenUIDes;

        //构造乳源质组件属性，并绑定实际组件类型。
        public ThingCompProperties_Galactogen()
        {
            compClass = typeof(ThingComp_Galactogen);
        }
    }

    //保存缪诺角色的乳源质资源、自动收集阈值和自动汲取模式，并提供相关操作接口。
    public class ThingComp_Galactogen : ThingComp
    {
        private const float GalactogenPerNutrition = 100f;

        public float MaxGalactogen = 50f;
        public float MinGalactogen = 0f;
        public float HouseGalactogen = 2f;
        public float CurrentGalactogen;
        public float AutoGather = 0.8f;
        public bool autoCollectEnabled = true;
        public GalactogenAutoCollectMode autoCollectMode = GalactogenAutoCollectMode.Milk;
        public int autoMilkAmount = 25;
        public int autoSlurryAmount = 1;

        //返回当前乳源质组件所属的小人。
        public Pawn SelfPawn => parent as Pawn;

        //返回当前乳源质组件使用的 XML 属性。
        public ThingCompProperties_Galactogen Props => (ThingCompProperties_Galactogen)props;

        //返回基础恢复量与角色属性加成合计并应用最终倍率后的每小时乳源质恢复量。
        public float RecoveryPerHour =>
            (Props.houseGalactogen + SelfPawn.GetStatValue(MunoDefDataRef.Muno_GalactogenRecovery))
            * SelfPawn.GetStatValue(MunoDefDataRef.Muno_GalactogenRecoveryFactor);

        //汇总当前生效装备效果每小时消耗的乳源质数量。
        public float EquipmentDrainPerHour
        {
            get
            {
                float totalDrain = 0f;
                List<Hediff> hediffs = SelfPawn.health.hediffSet.hediffs;
                for (int i = 0; i < hediffs.Count; i++)
                {
                    HediffComp_GalactogenDrain drainComp = hediffs[i].TryGetComp<HediffComp_GalactogenDrain>();
                    if (drainComp != null)
                    {
                        totalDrain += drainComp.DrainPerHour;
                    }
                }

                return totalDrain;
            }
        }

        //初始化乳源质组件的基础数值。
        public override void Initialize(CompProperties props)
        {
            base.Initialize(props);
            MaxGalactogen = Props.maxGalactogen;
            MinGalactogen = Props.minGalactogen;
            HouseGalactogen = Props.houseGalactogen;
        }

        //生成后若具备乳源质能力则同步基础储腺状态并刷新容量上限。
        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (GalactogenCapabilityUtility.HasGalactogen(SelfPawn))
            {
                GalactogenCapabilityUtility.SyncBaseGlandHediff(SelfPawn);
                RefreshLimits();
            }
        }

        //按最新属性刷新容量与恢复速率，并裁剪超出溢出上限的余量。
        public void RefreshLimits()
        {
            if (SelfPawn == null || !GalactogenCapabilityUtility.HasGalactogen(SelfPawn))
            {
                return;
            }

            MaxGalactogen =
                (Props.maxGalactogen + SelfPawn.GetStatValue(MunoDefDataRef.Muno_MaxGalactogen))
                * SelfPawn.GetStatValue(MunoDefDataRef.Muno_GalactogenCapacityFactor);
            HouseGalactogen = RecoveryPerHour;
            CurrentGalactogen = Mathf.Clamp(CurrentGalactogen, MinGalactogen, MaxGalactogen * 1.2f);
        }

        //按固定周期刷新容量、维持饥饿、产出乳源质并安排装备自动汲取。
        public override void CompTick()
        {
            base.CompTick();
            int tick = parent.HashOffsetTicks();
            bool refreshLimits = tick % 250 == 0;
            bool maintainFood = tick % 150 == 0;
            bool siphonWeapon = tick % 60 == 0;
#if RW_1_7
            //每小时结算和自动汲取分别落在 250 和 60 Tick 的周期内。
            if (!refreshLimits && !maintainFood && !siphonWeapon)
            {
                return;
            }
#endif
            if (!GalactogenCapabilityUtility.HasGalactogen(SelfPawn))
            {
                return;
            }

            if (refreshLimits)
            {
                GalactogenCapabilityUtility.SyncBaseGlandHediff(SelfPawn);
                RefreshLimits();
            }
            if (maintainFood)
            {
                MaintainFoodFromGalactogen();
            }
            if (tick % 2500 == 0)
            {
                CheckGalactogen();
            }
            if (siphonWeapon)
            {
                GalactogenWeaponLinkUtility.TickWeaponAutoSiphon(SelfPawn, this);
            }
            if (tick % 120 == 0)
            {
                GalactogenExtractionUtility.TryStartPeriodic(this);
            }
        }

        //按指定数量移除乳源质，并返回本次实际扣除数值。
        public float ReMoveAutoGalactogen(float count)
        {
            float previousValue = CurrentGalactogen;
            CurrentGalactogen = Mathf.Max(MinGalactogen, CurrentGalactogen - count);
            return previousValue - CurrentGalactogen;
        }

        //直接增减当前乳源质，并保证结果始终落在允许区间内。
        public void updateGalactogen(float value)
        {
            CurrentGalactogen = Mathf.Clamp(CurrentGalactogen + value, MinGalactogen, MaxGalactogen * 1.2f);
        }

        //判断指定工作是否属于乳源质收集流程。
        public static bool IsCollectionJob(JobDef jobDef)
        {
            return jobDef == MunoDefDataRef.JobDriver_SpawnMunoMilk
                || jobDef == MunoDefDataRef.JobDriver_SpawnConcentratedMulacte
                || jobDef == MunoDefDataRef.JobDef_AutoExtractMunoMilk
                || jobDef == MunoDefDataRef.JobDef_AutoExtractConcentratedMulacte;
        }

        //生成乳源质状态、启停、阈值、模式切换和手动浓浆收集命令。
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
            {
                yield return gizmo;
            }

            if (!GalactogenCapabilityUtility.HasGalactogen(SelfPawn))
            {
                yield break;
            }

            if (ShouldShowThresholdSlider())
            {
                yield return new MunoGizmo.Gizmo_GalactogenBar(SelfPawn);
            }

            if (Prefs.DevMode)
            {
                yield return BuildDebugSetCommand(0f);
                yield return BuildDebugSetCommand(0.25f);
                yield return BuildDebugSetCommand(0.75f);
                yield return BuildDebugSetCommand(1f);
                yield return BuildDebugSetCommand(1.2f);
            }

            if (!IsPlayerControllable())
            {
                yield break;
            }

            bool hasExtractor = GalactogenExtractorUtility.HasActiveExtractor(SelfPawn);
            yield return BuildAutoCollectToggle(hasExtractor);
            if (hasExtractor)
            {
                yield return BuildModeCommand();
            }

            yield return BuildManualSlurryCommand();
        }

        //保存和读取乳源质、触发阈值、启停状态、产物模式与各自的汲取数量。
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref MaxGalactogen, "MaxGalactogen", 50f);
            Scribe_Values.Look(ref MinGalactogen, "MinGalactogen", 0f);
            Scribe_Values.Look(ref HouseGalactogen, "HouseGalactogen", 2f);
            Scribe_Values.Look(ref CurrentGalactogen, "CurrentGalactogen", 0f);
            Scribe_Values.Look(ref AutoGather, "AutoGather", 0.8f);
            Scribe_Values.Look(ref autoCollectEnabled, "autoCollectEnabled", true);
            Scribe_Values.Look(ref autoCollectMode, "autoCollectMode", GalactogenAutoCollectMode.Milk);
            Scribe_Values.Look(ref autoMilkAmount, "autoMilkAmount", 25);
            Scribe_Values.Look(ref autoSlurryAmount, "autoSlurryAmount", 1);
        }

        //人物未处于饥饿状态时，每小时积累对应点数的乳源质。
        private void CheckGalactogen()
        {
            RefreshLimits();
            Need_Food food = SelfPawn?.needs?.food;
            if (food == null || SelfPawn.Dead)
            {
                return;
            }

            if (food.CurCategory == HungerCategory.Fed)
            {
                updateGalactogen(HouseGalactogen);
            }
        }

        //进入第一段饥饿条且尚有乳源质时，按比例消耗乳源质维持饱食度。
        private void MaintainFoodFromGalactogen()
        {
            Need_Food food = SelfPawn?.needs?.food;
            if (food == null || SelfPawn.Dead || CurrentGalactogen <= MinGalactogen)
            {
                return;
            }

            if (food.CurCategory == HungerCategory.Fed)
            {
                return;
            }

            float hungryLevel = food.MaxLevel * food.PercentageThreshHungry;
            float deficit = hungryLevel - food.CurLevel;
            if (deficit <= 0f)
            {
                return;
            }

            float stepMaxNutrition = Mathf.Max(food.FoodFallPerTick * 300f, 0.01f);
            float nutritionWanted = Mathf.Min(deficit, stepMaxNutrition);
            float spent = ReMoveAutoGalactogen(nutritionWanted * GalactogenPerNutrition);
            if (spent > 0f)
            {
                food.CurLevel += spent / GalactogenPerNutrition;
            }
        }

        //判断当前 Pawn 是否属于玩家可控制的己方成员。
        private bool IsPlayerControllable()
        {
            return SelfPawn != null && SelfPawn.IsColonistPlayerControlled;
        }

        //返回当前 Pawn 是否应该显示乳源质阈值滑条。
        private bool ShouldShowThresholdSlider()
        {
            if (SelfPawn == null || Find.Selector.NumSelected >= 2)
            {
                return false;
            }

            return SelfPawn.Faction == Faction.OfPlayer && SelfPawn.HostFaction == null && !SelfPawn.IsSlave;
        }

        //创建将当前乳源质直接设为指定容量比例的开发者调试按钮。
        private Command_Action BuildDebugSetCommand(float percentage)
        {
            return new Command_Action
            {
                defaultLabel = $"DEV: {percentage:P0}",
                defaultDesc = $"[调试] 将{Props.GalactogenUIName}设置为最大值的 {percentage:P0}",
                action = () => CurrentGalactogen = MaxGalactogen * percentage
            };
        }

        //创建自动收集启停按钮，并根据是否穿戴汲取装备显示当前产物。
        private Command_Toggle BuildAutoCollectToggle(bool hasExtractor)
        {
            string product = autoCollectMode == GalactogenAutoCollectMode.Milk ? "缪诺乳" : "乳源质浓浆";
            return new Command_Toggle
            {
                defaultLabel = hasExtractor ? "自动汲取：" + product : "自动收集缪诺乳",
                defaultDesc = hasExtractor
                    ? "开启后，乳源质达到设定阈值时，按资源条右上角的数量自动汲取为" + product + "。汲取后允许低于阈值，资源不足时仅产出可负担的整份数量。"
                    : "开启后，乳源质达到设定阈值时自动转换为缪诺乳。",
                icon = ProductIcon(hasExtractor ? autoCollectMode : GalactogenAutoCollectMode.Milk),
                isActive = () => autoCollectEnabled,
                toggleAction = () => autoCollectEnabled = !autoCollectEnabled
            };
        }

        //创建缪诺乳与乳源质浓浆之间的自动汲取模式切换按钮。
        private Command_Action BuildModeCommand()
        {
            GalactogenAutoCollectMode nextMode = autoCollectMode == GalactogenAutoCollectMode.Milk
                ? GalactogenAutoCollectMode.ConcentratedSlurry
                : GalactogenAutoCollectMode.Milk;
            string currentName = autoCollectMode == GalactogenAutoCollectMode.Milk ? "缪诺乳" : "乳源质浓浆";
            string nextName = nextMode == GalactogenAutoCollectMode.Milk ? "缪诺乳" : "乳源质浓浆";
            return new Command_Action
            {
                defaultLabel = "汲取模式：" + currentName,
                defaultDesc = "当前自动汲取产物为" + currentName + "。点击切换为" + nextName + "。",
                icon = ProductIcon(autoCollectMode),
                action = () => autoCollectMode = nextMode
            };
        }

        //创建立即消耗一百乳源质并在脚下生成一份浓浆的手动命令。
        private Command_Action BuildManualSlurryCommand()
        {
            bool collecting = IsCollectionJob(SelfPawn.CurJobDef);
            bool blocked = collecting || SelfPawn.Downed || SelfPawn.Drafted || SelfPawn.InMentalState || CurrentGalactogen < 100f;
            return new Command_Action
            {
                defaultLabel = "收集乳源质浓浆",
                defaultDesc = "将 100 点乳源质转换为 1 份乳源质浓浆。",
                icon = ProductIcon(GalactogenAutoCollectMode.ConcentratedSlurry),
                Disabled = blocked,
                disabledReason = collecting
                    ? "当前正在收集乳源质"
                    : SelfPawn.Downed ? "小人已倒下"
                    : SelfPawn.Drafted ? "小人已被征召"
                    : SelfPawn.InMentalState ? "小人正处于精神崩溃中"
                    : "乳源质不足",
                action = delegate
                {
                    Job job = JobMaker.MakeJob(MunoDefDataRef.JobDriver_SpawnConcentratedMulacte, SelfPawn);
                    job.count = 1;
                    SelfPawn.jobs.StartJob(job, JobCondition.InterruptForced);
                }
            };
        }

        //返回指定自动汲取模式对应的产物图标。
        private static Texture2D ProductIcon(GalactogenAutoCollectMode mode)
        {
            string path = mode == GalactogenAutoCollectMode.Milk
                ? "Item/Resource/MunoRace_MunoMilk/MunoRace_MunoMilk"
                : "Item/Resource/MunoRace_ConcentratedMulacte/MunoRace_ConcentratedMulacte";
            return ContentFinder<Texture2D>.Get(path, true);
        }
    }
}
