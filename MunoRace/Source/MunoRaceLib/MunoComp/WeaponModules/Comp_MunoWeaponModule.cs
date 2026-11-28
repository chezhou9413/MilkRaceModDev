using RimWorld;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //配置武器允许安装的加强模块类型列表。
    public class CompProperties_MunoWeaponModule : CompProperties
    {
        public List<MunoWeaponModuleCategory> supportedCategories = new List<MunoWeaponModuleCategory>();

        //绑定武器模块组件的运行类型。
        public CompProperties_MunoWeaponModule()
        {
            compClass = typeof(Comp_MunoWeaponModule);
        }
    }

    //保存武器当前安装的加强模块，通过原版属性倍率与连发间隔补丁实时生效。
    public class Comp_MunoWeaponModule : ThingComp
    {
        private ThingDef installedModuleDef;

        public CompProperties_MunoWeaponModule Props => (CompProperties_MunoWeaponModule)props;

        public ThingDef InstalledModuleDef => installedModuleDef;

        public MunoWeaponModuleExtension InstalledExtension => installedModuleDef?.GetModExtension<MunoWeaponModuleExtension>();

        //检查指定模块是否适配当前武器。
        public bool CanInstall(ThingDef moduleDef, out string failReason)
        {
            failReason = null;
            MunoWeaponModuleExtension ext = moduleDef?.GetModExtension<MunoWeaponModuleExtension>();
            if (ext == null)
            {
                failReason = "该物品不是有效的武器加强模块。";
                return false;
            }

            if (Props.supportedCategories == null || !Props.supportedCategories.Contains(ext.requiredCategory))
            {
                failReason = "当前武器不支持安装" + moduleDef.label + "。";
                return false;
            }

            if (installedModuleDef == moduleDef)
            {
                failReason = "当前武器已经安装了" + moduleDef.label + "。";
                return false;
            }

            return true;
        }

        //安装新模块；若此前已有模块，则先将旧模块退还到地面避免浪费。
        public void InstallModule(ThingDef moduleDef, Pawn installer)
        {
            if (installedModuleDef != null && installer?.Map != null && installer.Spawned)
            {
                Thing oldModule = ThingMaker.MakeThing(installedModuleDef);
                GenPlace.TryPlaceThing(oldModule, installer.Position, installer.Map, ThingPlaceMode.Near);
            }

            installedModuleDef = moduleDef;
        }

        //卸下当前武器上的模块并放置在小人脚下。
        public void UninstallModule(Pawn pawn)
        {
            if (installedModuleDef == null || pawn?.Map == null || !pawn.Spawned)
            {
                return;
            }

            Thing module = ThingMaker.MakeThing(installedModuleDef);
            installedModuleDef = null;
            GenPlace.TryPlaceThing(module, pawn.Position, pawn.Map, ThingPlaceMode.Near);
            Messages.Message("已从" + parent.LabelShort + "卸下" + module.LabelShort + "。", pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        //向原版 StatWorker 提供伤害、穿甲、射击冷却与各距离精准度倍率。
        public override float GetStatFactor(StatDef stat)
        {
            MunoWeaponModuleExtension ext = InstalledExtension;
            if (ext == null || stat == null)
            {
                return 1f;
            }

            if (stat == StatDefOf.RangedWeapon_DamageMultiplier)
            {
                return ext.damageFactor;
            }
            if (stat == StatDefOf.RangedWeapon_ArmorPenetrationMultiplier)
            {
                return ext.armorPenetrationFactor;
            }
            if (stat == StatDefOf.RangedWeapon_Cooldown)
            {
                return ext.cooldownFactor;
            }
            if (stat == StatDefOf.AccuracyTouch
                || stat == StatDefOf.AccuracyShort
                || stat == StatDefOf.AccuracyMedium
                || stat == StatDefOf.AccuracyLong)
            {
                return ext.accuracyFactor;
            }

            return 1f;
        }

        //在武器名称后追加已安装模块的简短标识。
        public override string TransformLabel(string label)
        {
            MunoWeaponModuleExtension ext = InstalledExtension;
            if (ext == null || ext.shortTag.NullOrEmpty())
            {
                return label;
            }

            return label + " [" + ext.shortTag + "]";
        }

        //在物品检查面板显示当前已安装模块及其效果。
        public override string CompInspectStringExtra()
        {
            MunoWeaponModuleExtension ext = InstalledExtension;
            if (installedModuleDef == null || ext == null)
            {
                return null;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("已安装模块：").Append(installedModuleDef.LabelCap);
            List<string> effects = new List<string>();
            if (!Mathf.Approximately(ext.damageFactor, 1f))
                effects.Add("伤害×" + ext.damageFactor.ToStringPercent());
            if (!Mathf.Approximately(ext.armorPenetrationFactor, 1f))
                effects.Add("穿甲×" + ext.armorPenetrationFactor.ToStringPercent());
            if (!Mathf.Approximately(ext.cooldownFactor, 1f))
                effects.Add("间隔×" + ext.cooldownFactor.ToStringPercent());
            if (!Mathf.Approximately(ext.accuracyFactor, 1f))
                effects.Add("精度×" + ext.accuracyFactor.ToStringPercent());
            if (effects.Count > 0)
                sb.Append("（").Append(string.Join("，", effects)).Append("）");
            return sb.ToString();
        }

        //为已安装模块的武器提供卸下模块的操作按钮。
        public IEnumerable<Gizmo> GetModuleGizmos(Pawn pawn)
        {
            if (installedModuleDef == null || pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Downed)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "卸下：" + installedModuleDef.label,
                defaultDesc = "从当前主武器上卸下" + installedModuleDef.label + "并放到地面。",
                icon = installedModuleDef.uiIcon,
                action = delegate { UninstallModule(pawn); }
            };
        }

        //保存和读取已安装的模块 Def。
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Defs.Look(ref installedModuleDef, "installedModuleDef");
        }
    }
}
