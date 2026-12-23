using MunoRaceLib.Tool;
using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoComp
{
    //配置狂乱触手甲生成触手个体的存续时间与索敌半径。
    public class CompProperties_TentacleMinionController : CompProperties
    {
        public int lifetimeTicks = 15000;
        public float enemySearchRadius = 40f;

        //绑定触手个体控制组件类型。
        public CompProperties_TentacleMinionController()
        {
            compClass = typeof(Comp_TentacleMinionController);
        }
    }

    //控制触手个体的限时崩解与未征召时的自动攻击。
    public class Comp_TentacleMinionController : ThingComp
    {
        private int spawnedTick = -1;
        private int nextTargetScanTick;

        //返回触手个体控制属性。
        private CompProperties_TentacleMinionController Props => (CompProperties_TentacleMinionController)props;

        //返回所属的触手个体单位。
        private Pawn Pawn => parent as Pawn;

        //生成后归属玩家派系并确保征召控制器就绪。
        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad)
            {
                spawnedTick = Find.TickManager.TicksGame;
                nextTargetScanTick = spawnedTick + 15;
            }

            Pawn pawn = Pawn;
            if (pawn != null && Faction.OfPlayer != null && pawn.Faction != Faction.OfPlayer)
            {
                pawn.SetFaction(Faction.OfPlayer);
            }

            if (pawn != null && pawn.drafter == null)
            {
                PawnComponentsUtility.AddAndRemoveDynamicComponents(pawn, actAsIfSpawned: true);
            }
        }

        //持续检查存续上限，并在未征召时定期寻找附近敌对目标。
        public override void CompTick()
        {
            base.CompTick();
            Pawn pawn = Pawn;
            if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.Map == null)
            {
                return;
            }

            if (spawnedTick < 0)
            {
                spawnedTick = Find.TickManager.TicksGame;
            }

            if (Find.TickManager.TicksGame - spawnedTick >= Props.lifetimeTicks)
            {
                Vanish(pawn, expired: true);
                return;
            }

            if (Find.TickManager.TicksGame >= nextTargetScanTick)
            {
                nextTargetScanTick = Find.TickManager.TicksGame + 45;
                TryAttackNearestEnemy(pawn);
            }
        }

        //控制器和限时状态共用消失逻辑，只有自然到期才在原地留下乳源质。
        internal static void Vanish(Pawn pawn, bool expired)
        {
            if (pawn.Destroyed) return;

#if RW_1_7
            if (expired && pawn.Spawned && !pawn.Dead)
            {
                FilthGalactogenTool.SpawnFilthGalactogen(pawn);
            }
#endif
            pawn.Destroy(DestroyMode.Vanish);
        }

        //按距离和射界切换射击与近战，保留玩家指令和正在进行的瞄准。
        private void TryAttackNearestEnemy(Pawn pawn)
        {
            if (pawn.Drafted || pawn.Downed || pawn.stances == null || pawn.jobs == null || pawn.mindState == null)
            {
                return;
            }

#if RW_1_7
            if (pawn.CurJob?.playerForced == true || pawn.stances.curStance is Stance_Warmup)
            {
                return;
            }
#endif

            Pawn enemy = FindNearestHostilePawn(pawn, out JobDef attackDef);
            if (enemy == null || (pawn.CurJobDef == attackDef && pawn.CurJob.targetA.Thing == enemy))
            {
                return;
            }

            Job attackJob = JobMaker.MakeJob(attackDef, enemy);
            attackJob.expiryInterval = 300;
            attackJob.checkOverrideOnExpire = true;
            if (attackDef == JobDefOf.AttackStatic)
            {
                attackJob.endIfCantShootTargetFromCurPos = true;
            }
            else
            {
                attackJob.canBashDoors = true;
                attackJob.canBashFences = true;
                attackJob.locomotionUrgency = LocomotionUrgency.Sprint;
                attackJob.killIncappedTarget = true;
            }
            pawn.mindState.enemyTarget = enemy;
            pawn.jobs.StartJob(attackJob, JobCondition.InterruptForced);
        }

        //寻找最近的可射击或可追击目标，贴身时用触手镰刃。
        private Pawn FindNearestHostilePawn(Pawn pawn, out JobDef attackDef)
        {
            attackDef = JobDefOf.AttackMelee;
            float maxDistSq = Props.enemySearchRadius * Props.enemySearchRadius;
            Pawn bestTarget = null;
            float bestDistSq = float.MaxValue;
            IReadOnlyList<Pawn> allPawns = pawn.Map.mapPawns.AllPawnsSpawned;

            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn candidate = allPawns[i];
                if (candidate == null || candidate == pawn || candidate.Dead || candidate.Destroyed || candidate.Downed)
                {
                    continue;
                }

                if (!candidate.HostileTo(pawn))
                {
                    continue;
                }

                float distSq = (candidate.Position - pawn.Position).LengthHorizontalSquared;
                if (distSq > maxDistSq || distSq >= bestDistSq)
                {
                    continue;
                }

                JobDef candidateAttack = JobDefOf.AttackMelee;
#if RW_1_7
                if (!pawn.Position.AdjacentTo8WayOrInside(candidate.Position)
                    && pawn.equipment?.PrimaryEq?.PrimaryVerb is { IsMeleeAttack: false } gun
                    && gun.Available() && gun.CanHitTarget(candidate))
                {
                    candidateAttack = JobDefOf.AttackStatic;
                }
#endif
                if (candidateAttack == JobDefOf.AttackMelee && !pawn.CanReach(candidate, PathEndMode.Touch, Danger.Deadly))
                {
                    continue;
                }

                attackDef = candidateAttack;
                bestDistSq = distSq;
                bestTarget = candidate;
            }

            return bestTarget;
        }

        //在检视面板中显示触手个体剩余存续时间。
        public override string CompInspectStringExtra()
        {
            if (spawnedTick < 0)
            {
                return null;
            }

            int remaining = Props.lifetimeTicks - (Find.TickManager.TicksGame - spawnedTick);
            if (remaining < 0)
            {
                remaining = 0;
            }

            return "剩余存续时间：" + remaining.ToStringTicksToPeriod();
        }

        //保存触手个体生成时刻与下次索敌时间。
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref spawnedTick, "spawnedTick", -1);
            Scribe_Values.Look(ref nextTargetScanTick, "nextTargetScanTick", 0);
        }
    }
}
