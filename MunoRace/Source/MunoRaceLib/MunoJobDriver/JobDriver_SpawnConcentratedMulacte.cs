using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoDefRef;
using MunoRaceLib.MunoGenes;
using MunoRaceLib.Tool;
using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoJobDriver
{
    //将角色自身的乳源质手动收集为浓浆。
    public class JobDriver_SpawnConcentratedMulacte : JobDriver
    {
        private const int DurationTicks = 200;

        //原地收集无需预留其他目标。
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        //收集期间持续检查资格，完成后结算产物。
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn.Drafted || !pawn.Spawned || pawn.Downed || !GalactogenCapabilityUtility.CanCollect(pawn));
            this.FailOnDespawnedOrNull(TargetIndex.A);
            Toil waitToil = Toils_General.Wait(DurationTicks);
            //显示进度条
            waitToil.WithProgressBarToilDelay(TargetIndex.A);
            //角色面向方向
            waitToil.handlingFacing = true;
            waitToil.tickAction = () =>
            {
                if (pawn.IsHashIntervalTick(5))
                {
                    FilthGalactogenTool.SpawnMilkSplatter(pawn.Position.ToVector3Shifted(), pawn.Map, 4);
                }
                if (pawn.IsHashIntervalTick(30))
                {
                    if (Rand.Chance(0.4f))
                    {
                        FilthGalactogenTool.SpawnFilthGalactogen(pawn);
                    }
                }
            };
            yield return waitToil;
            //产生物品
            Toil spawnToil = Toils_General.Do(() =>
            {
                ThingComp_Galactogen galactogen = pawn.GetComp<ThingComp_Galactogen>();

                //检查组件还在，且当前位置有效
                if (galactogen != null && pawn.Map != null)
                {
                    int targetCount = this.job.count > 0 ? this.job.count : 1;
                    float required = 100f * targetCount;
                    if (galactogen.CurrentGalactogen - galactogen.MinGalactogen >= required)
                    {
                        galactogen.ReMoveAutoGalactogen(required);
                        Thing item = ThingMaker.MakeThing(MunoDefDataRef.MunoRace_ConcentratedMulacte);
                        item.stackCount = targetCount;
                        GenSpawn.Spawn(item, pawn.Position, pawn.Map);
                        Messages.Message(pawn.LabelShort + "产生了" + MunoDefDataRef.MunoRace_ConcentratedMulacte.label, pawn, MessageTypeDefOf.PositiveEvent);
                    }
                    else
                    {
                        Messages.Message(pawn.LabelShort + "的乳源质不足，无法产生" + MunoDefDataRef.MunoRace_ConcentratedMulacte.label, pawn, MessageTypeDefOf.NegativeEvent);
                    }
                }
            });
            yield return spawnToil;
        }
    }
}
