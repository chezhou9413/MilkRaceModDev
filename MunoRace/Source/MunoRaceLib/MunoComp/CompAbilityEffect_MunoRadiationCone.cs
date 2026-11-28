using MunoRaceLib.MunoDefRef;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //计算激光炮锥形格、绘制瞄准预览，并对格内 Pawn 与建筑各施加一次热能伤害。
    public class CompAbilityEffect_MunoRadiationCone : CompAbilityEffect
    {
        private readonly List<IntVec3> affectedCells = new List<IntVec3>();
        private readonly HashSet<Thing> affectedThings = new HashSet<Thing>();

        //返回能力 Verb 上由 XML 配置的锥形辐射参数。
        private VerbProperties_MunoRadiationCone ConeProps
        {
            get { return parent.verb?.verbProps as VerbProperties_MunoRadiationCone; }
        }

        //校验目标、武器类型、XML 参数和武器槽加共享备用槽数量。
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (!base.Valid(target, throwMessages))
            {
                return false;
            }

            Pawn pawn = parent.pawn;
            ThingWithComps weapon = pawn?.equipment?.Primary;
            Comp_GalactogenStorageWeapon storage = weapon?.GetComp<Comp_GalactogenStorageWeapon>();
            if (weapon?.def != MunoDefDataRef.Gun_MunoLC || storage == null || ConeProps == null || ConeProps.damageDef == null)
            {
                if (throwMessages)
                {
                    Messages.Message("缪诺激光炮的辐射放射配置无效。", pawn, MessageTypeDefOf.RejectInput);
                }

                return false;
            }

            if (!GalactogenStorageUtility.HasEnough(pawn, storage, ConeProps.storageCost))
            {
                if (throwMessages)
                {
                    string reason = GalactogenStorageUtility.GetWeaponUnavailableReason(pawn, storage, "激光炮乳源质充能不足。");
                    Messages.Message(reason, pawn, MessageTypeDefOf.RejectInput);
                }

                return false;
            }

            return target.Cell.IsValid && target.Cell != pawn.Position;
        }

        //以原版范围边线绘制当前 XML 射程和锥角计算出的全部有效格。
        public override void DrawEffectPreview(LocalTargetInfo target)
        {
            base.DrawEffectPreview(target);
            GenDraw.DrawFieldEdges(CalculateAffectedCells(target, out _));
        }

        //暖机完成后扣除一次浓浆，再对锥形内所有有效 Pawn 与建筑进行去重伤害。
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);

            Pawn pawn = parent.pawn;
            ThingWithComps weapon = pawn?.equipment?.Primary;
            Comp_GalactogenStorageWeapon storage = weapon?.GetComp<Comp_GalactogenStorageWeapon>();
            VerbProperties_MunoRadiationCone props = ConeProps;
            if (weapon?.def != MunoDefDataRef.Gun_MunoLC || storage == null || props?.damageDef == null)
            {
                Messages.Message("缪诺激光炮已被卸下，辐射放射已取消。", pawn, MessageTypeDefOf.RejectInput);
                return;
            }

            if (!GalactogenStorageUtility.TryConsume(pawn, storage, props.storageCost, "激光炮浓浆槽与储存罐均不足，辐射放射已取消。"))
            {
                return;
            }

            affectedThings.Clear();
            MunoRadiationConeGeometry geometry;
            List<IntVec3> cells = CalculateAffectedCells(target, out geometry);
#if !RW_1_7
            SpawnGroundEffects(cells, props);
#endif
            for (int i = 0; i < cells.Count; i++)
            {
                List<Thing> things = cells[i].GetThingList(pawn.Map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (thing != pawn && !thing.Destroyed && (thing is Pawn || thing is Building))
                    {
                        affectedThings.Add(thing);
                    }
                }
            }

            if (geometry.IsValid)
            {
                Mote_MunoRadiationConeEffect.Spawn(pawn.Map, geometry, affectedThings);
            }

            foreach (Thing thing in affectedThings)
            {
                float angle = (thing.Position - pawn.Position).AngleFlat;
                thing.TakeDamage(new DamageInfo(props.damageDef, props.damageAmount, props.armorPenetration, angle, pawn));
            }
        }

#if !RW_1_7
        //只在有效锥形格内散布贴地薄雾，以不同角度和停留时间自然消散。
        private void SpawnGroundEffects(List<IntVec3> cells, VerbProperties_MunoRadiationCone props)
        {
            Map map = parent.pawn.Map;
            if (props.coneFleckDef != null && props.coneFleckChancePerCell > 0f)
            {
                float chance = Mathf.Clamp01(props.coneFleckChancePerCell);
                for (int i = 0; i < cells.Count; i++)
                {
                    IntVec3 cell = cells[i];
                    if (Rand.Chance(chance) && cell.ShouldSpawnMotesAt(map))
                    {
                        Vector3 position = cell.ToVector3Shifted() + Gen.RandomHorizontalVector(0.32f);
                        FleckCreationData data = FleckMaker.GetDataStatic(position, map, props.coneFleckDef, props.coneFleckScale.RandomInRange);
                        data.rotation = Rand.Range(0f, 360f);
                        data.solidTimeOverride = props.coneFleckDef.solidTime * Rand.Range(0.7f, 1.3f);
                        map.flecks.CreateFleck(data);
                    }
                }
            }
        }

#endif
        //根据共享锥形几何筛选格子，并使用原版射线判定阻止伤害穿墙。
        private List<IntVec3> CalculateAffectedCells(
            LocalTargetInfo target,
            out MunoRadiationConeGeometry geometry)
        {
            affectedCells.Clear();
            Pawn pawn = parent.pawn;
            VerbProperties_MunoRadiationCone props = ConeProps;
            if (!MunoRadiationConeGeometry.TryCreate(pawn, target, props, out geometry))
            {
                return affectedCells;
            }

            IntVec3 origin = pawn.Position;
            Map map = pawn.Map;
            Verb verb = parent.verb;
            int cellCount = GenRadial.NumCellsInRadius(geometry.Range);
            for (int i = 0; i < cellCount; i++)
            {
                IntVec3 cell = origin + GenRadial.RadialPattern[i];
                //锥形判定同时排除起点和超出射程的格子，只对剩余格子检查原版射线。
                if (!cell.InBounds(map) || !geometry.Contains(cell.ToVector3Shifted()))
                {
                    continue;
                }

                if (verb.TryFindShootLineFromTo(origin, cell, out _))
                {
                    affectedCells.Add(cell);
                }
            }

            return affectedCells;
        }
    }
}
