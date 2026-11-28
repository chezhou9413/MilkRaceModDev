using MunoRaceLib.MunoComp;
using MunoRaceLib.MunoScenarios;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoRecording
{
    //保存摄像机状态，定期请求拍摄任务，统计精彩片段并将完整片段写入普通或顶级录像带。
    public class Comp_MunoCamera : ThingComp
    {
        private int clips;
        private int highlightClips;
        private int nextCaptureTick;

        //返回摄像机是否已经冷却完成，可以发起下一段拍摄。
        public bool CanStart => Find.TickManager.TicksGame >= nextCaptureTick;

#if RW_1_7
        //由穿戴中的摄像机每 250 Tick 检查一次拍摄，沿用自由殖民者的范围。
        public override void CompTickRare()
        {
            Pawn wearer = (parent as Apparel)?.Wearer;
            if (wearer?.Spawned == true && wearer.IsFreeColonist)
                Sample(wearer);
        }
#endif

        //在摄像间隔到期后请求自动任务，不直接增加录像进度。
        public void Sample(Pawn wearer)
        {
            MunoCameraJobUtility.TryAutomatic(wearer, this);
        }

        //设置下一次自动拍摄的随机时刻。
        public void ScheduleNextCapture()
        {
            nextCaptureTick = Find.TickManager.TicksGame
                + MunoStoryUtility.DaysToTicks(MunoStoryConfigDef.Current.recordingIntervalDays.RandomInRange);
        }

        //接收任务成功完成的片段，精彩片段达标时产出顶级录像带，否则产出普通录像带。
        public void RecordClip(Pawn wearer, Pawn subject = null)
        {
            MunoStoryConfigDef config = MunoStoryConfigDef.Current;
            clips = System.Math.Min(clips + 1, config.recordingsPerTape);
            if (IsHighlightMoment(subject))
            {
                highlightClips = System.Math.Min(highlightClips + 1, clips);
            }

            if (clips < config.recordingsPerTape) return;

            int neededHighlights = System.Math.Max(1, config.recordingsPerTape / 2);
            bool topTier = highlightClips >= neededHighlights;
            string tapeDefName = topTier ? "Muno_TopRecordingTape" : "Muno_RecordingTape";
            Thing tape = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(tapeDefName));
            if (!GenPlace.TryPlaceThing(tape, wearer.Position, wearer.Map, ThingPlaceMode.Near))
            {
                tape.Destroy();
                Log.Error("缪诺摄像机无法在拍摄者附近放置录像带，已保留完整拍摄进度。");
                return;
            }

            tape.SetForbidden(false);
            clips = 0;
            highlightClips = 0;
            string msg = topTier
                ? wearer.LabelShortCap + " 捕捉到了高收视率素材，完成了一份顶级录像带！"
                : wearer.LabelShortCap + " 完成了一份生存录像。";
            Messages.Message(msg, tape, MessageTypeDefOf.PositiveEvent, false);
        }

        //判断本次取景对象是否处于具有节目看点的精彩状态。
        private static bool IsHighlightMoment(Pawn subject)
        {
            if (subject == null)
            {
                return Rand.Chance(0.2f);
            }

            if (subject.Drafted || subject.Inspired || subject.mindState?.enemyTarget != null)
            {
                return true;
            }

            if (subject.CurJobDef == JobDefOf.AttackMelee || subject.CurJobDef == JobDefOf.AttackStatic
                || subject.CurJobDef == JobDefOf.Lovin || ThingComp_Galactogen.IsCollectionJob(subject.CurJobDef))
            {
                return true;
            }

            if (subject.apparel != null && subject.apparel.PsychologicallyNude)
            {
                return true;
            }

            ThingComp_Galactogen galComp = subject.GetComp<ThingComp_Galactogen>();
            if (galComp != null && galComp.MaxGalactogen > 0f && galComp.CurrentGalactogen > galComp.MaxGalactogen)
            {
                return true;
            }

            return Rand.Chance(0.2f);
        }

        //展示自动拍摄状态、当前片段与精彩片段进度和拍摄间隔。
        public override string CompInspectStringExtra()
        {
            MunoStoryConfigDef config = MunoStoryConfigDef.Current;
            int neededHighlights = System.Math.Max(1, config.recordingsPerTape / 2);
            int remaining = System.Math.Max(0, nextCaptureTick - Find.TickManager.TicksGame);
            return "定期自动拍摄\n录像片段：" + clips + "/" + config.recordingsPerTape
                + "（精彩片段：" + highlightClips + "/" + neededHighlights + "）"
                + (remaining > 0 ? "\n整理录像：" + remaining.ToStringTicksToPeriod() : "\n可以开始下一段拍摄");
        }

        //保存摄像机的拍摄进度、精彩片段计数和下一次拍摄时刻。
        public override void PostExposeData()
        {
            Scribe_Values.Look(ref clips, "clips");
            Scribe_Values.Look(ref highlightClips, "highlightClips");
            Scribe_Values.Look(ref nextCaptureTick, "nextCaptureTick");
        }
    }
}
