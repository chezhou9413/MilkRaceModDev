using RimWorld;
using RimWorld.Utility;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MunoRaceLib.MunoBiotech.Apparel
{
    //表示灭火背包当前选用的单一装填原料模式。
    public enum MunoFirefoamFuelMode
    {
        MunoWhey,
        Chemfuel
    }

    //扩展原版可装填护甲属性，为灭火背包增加第二种可切换原料配置。
    public class CompProperties_MunoFirefoamPack : CompProperties_ApparelReloadable
    {
        public ThingDef alternateAmmoDef;
        public int alternateAmmoCountToRefill = 30;

        //绑定双模式灭火背包运行组件。
        public CompProperties_MunoFirefoamPack()
        {
            compClass = typeof(Comp_MunoFirefoamPack);
        }
    }

    //支持在缪诺乳清与化合燃料之间切换装填且严格禁止混用的灭火背包组件。
    public class Comp_MunoFirefoamPack : CompApparelReloadable, IReloadableComp
    {
        private MunoFirefoamFuelMode fuelMode = MunoFirefoamFuelMode.MunoWhey;

        public new CompProperties_MunoFirefoamPack Props => (CompProperties_MunoFirefoamPack)props;

        //返回当前模式对应的装填原料 Def。
        public new ThingDef AmmoDef => fuelMode == MunoFirefoamFuelMode.MunoWhey
            ? (Props.ammoDef ?? MunoBiotechDefOf.MunoRace_MunoWhey)
            : (Props.alternateAmmoDef ?? ThingDefOf.Chemfuel);

        //返回当前模式完整装填一次所需的原料数量。
        private int CurrentAmmoCountToRefill => fuelMode == MunoFirefoamFuelMode.MunoWhey
            ? (Props.ammoCountToRefill > 0 ? Props.ammoCountToRefill : 40)
            : (Props.alternateAmmoCountToRefill > 0 ? Props.alternateAmmoCountToRefill : 30);

        ThingDef IReloadableComp.AmmoDef => AmmoDef;

        bool IReloadableComp.NeedsReload(bool allowForcedReload)
        {
            if (AmmoDef == null)
            {
                return false;
            }

            return allowForcedReload ? RemainingCharges != MaxCharges : RemainingCharges == 0;
        }

        int IReloadableComp.MinAmmoNeeded(bool allowForcedReload)
        {
            return ((IReloadableComp)this).NeedsReload(allowForcedReload) ? CurrentAmmoCountToRefill : 0;
        }

        int IReloadableComp.MaxAmmoNeeded(bool allowForcedReload)
        {
            return ((IReloadableComp)this).NeedsReload(allowForcedReload) ? CurrentAmmoCountToRefill : 0;
        }

        int IReloadableComp.MaxAmmoAmount()
        {
            return AmmoDef == null ? 0 : CurrentAmmoCountToRefill;
        }

        //仅接受当前模式对应的单一原料进行装填，防止混用。
        void IReloadableComp.ReloadFrom(Thing ammo)
        {
            if (ammo == null || ammo.def != AmmoDef || !((IReloadableComp)this).NeedsReload(true))
            {
                return;
            }

            int needed = CurrentAmmoCountToRefill;
            if (ammo.stackCount < needed)
            {
                return;
            }

            ammo.SplitOff(needed).Destroy();
            remainingCharges = MaxCharges;
            if (Props.soundReload != null && Wearer?.Map != null)
            {
                Props.soundReload.PlayOneShot(new TargetInfo(Wearer.Position, Wearer.Map));
            }
        }

        //返回缺少当前模式原料时的明确提示。
        string IReloadableComp.DisabledReason(int minNeeded, int maxNeeded)
        {
            if (AmmoDef == null)
            {
                return "灭火背包未装填原料。";
            }

            return "需要 " + CurrentAmmoCountToRefill + " 份" + AmmoDef.label + "重新装填。";
        }

        //校验剩余次数并使用当前模式对应的缺料说明。
        public override bool CanBeUsed(out string reason)
        {
            if (remainingCharges <= 0)
            {
                reason = ((IReloadableComp)this).DisabledReason(CurrentAmmoCountToRefill, CurrentAmmoCountToRefill);
                return false;
            }

            return base.CanBeUsed(out reason);
        }

        //在穿戴时追加原料模式切换与清空当前原料按钮。
        public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetWornGizmosExtra())
            {
                yield return gizmo;
            }

            Pawn wearer = Wearer;
            if (wearer == null || !wearer.IsColonistPlayerControlled)
            {
                yield break;
            }

            string currentName = fuelMode == MunoFirefoamFuelMode.MunoWhey ? "缪诺乳清" : "化合燃料";
            string nextName = fuelMode == MunoFirefoamFuelMode.MunoWhey ? "化合燃料" : "缪诺乳清";
            bool hasFuelLoaded = remainingCharges > 0;

            yield return new Command_Action
            {
                defaultLabel = "灭火原料：" + currentName,
                defaultDesc = "当前装填模式为" + currentName + "（" + CurrentAmmoCountToRefill + " 份/次）。点击切换为" + nextName + "。两种原料不能混用。",
                icon = AmmoDef?.uiIcon,
                Disabled = hasFuelLoaded,
                disabledReason = "已有装填原料，不能混用；请先清空或用完当前原料",
                action = delegate
                {
                    fuelMode = fuelMode == MunoFirefoamFuelMode.MunoWhey
                        ? MunoFirefoamFuelMode.Chemfuel
                        : MunoFirefoamFuelMode.MunoWhey;
                }
            };

            if (hasFuelLoaded && wearer.Spawned && wearer.Map != null && !wearer.Downed)
            {
                yield return new Command_Action
                {
                    defaultLabel = "清空灭火原料",
                    defaultDesc = "卸出当前装填的" + currentName + "，以便切换为" + nextName + "装填。",
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel", true),
                    action = delegate { EjectLoadedFuel(wearer); }
                };
            }
        }

        //将当前已装填的单一原料卸出到脚下并清空背包次数。
        private void EjectLoadedFuel(Pawn wearer)
        {
            if (remainingCharges <= 0 || wearer?.Map == null || !wearer.Spawned)
            {
                return;
            }

            ThingDef currentDef = AmmoDef;
            int count = CurrentAmmoCountToRefill;
            remainingCharges = 0;
            if (currentDef != null && count > 0)
            {
                Thing refund = ThingMaker.MakeThing(currentDef);
                refund.stackCount = count;
                GenPlace.TryPlaceThing(refund, wearer.Position, wearer.Map, ThingPlaceMode.Near);
            }
        }

        //在检查栏显示当前灭火原料模式。
        public override string CompInspectStringExtra()
        {
            string baseInfo = base.CompInspectStringExtra();
            string modeLine = "装填原料模式：" + (AmmoDef != null ? AmmoDef.label : "未知");
            return baseInfo.NullOrEmpty() ? modeLine : baseInfo + "\n" + modeLine;
        }

        //保存和读取当前选定的装填原料模式。
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref fuelMode, "fuelMode", MunoFirefoamFuelMode.MunoWhey);
        }
    }
}
