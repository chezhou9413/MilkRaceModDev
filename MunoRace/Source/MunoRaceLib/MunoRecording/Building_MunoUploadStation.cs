using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace MunoRaceLib.MunoRecording
{
    //让殖民者选择上传普通或顶级录像带的数量，并到上传站完成兑换。
    public class Building_MunoUploadStation : Building
    {
        //右键列出当前地图可上传的普通与顶级录像带数量以及不可使用的原因。
        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn)
        {
            foreach (FloatMenuOption option in base.GetFloatMenuOptions(pawn)) yield return option;
            if (Faction != Faction.OfPlayer || !pawn.IsColonistPlayerControlled) yield break;
            string reason = MunoRecordingExchange.UnavailableReason(pawn);
            if (reason == null && this.IsForbidden(pawn)) reason = "上传站已被禁用";
            if (reason == null && !pawn.CanReach(this, PathEndMode.InteractionCell, Danger.Some)) reason = "无法到达上传站";
            if (reason == null && !pawn.CanReserve(this)) reason = "上传站正在使用中";
            int normalTotal = MunoRecordingExchange.AvailableTapeCount(Map, topTier: false);
            int topTotal = MunoRecordingExchange.AvailableTapeCount(Map, topTier: true);
            if (reason == null && normalTotal == 0 && topTotal == 0) reason = "地图上没有未禁用的录像带";
            if (reason != null)
            {
                yield return new FloatMenuOption("无法上传录像带：" + reason, null);
                yield break;
            }

            foreach (FloatMenuOption option in BuildUploadOptions(pawn, topTotal, topTier: true))
            {
                yield return option;
            }

            foreach (FloatMenuOption option in BuildUploadOptions(pawn, normalTotal, topTier: false))
            {
                yield return option;
            }
        }

        //按指定档位生成不同批量的上传右键选项。
        private IEnumerable<FloatMenuOption> BuildUploadOptions(Pawn pawn, int total, bool topTier)
        {
            if (total <= 0) yield break;
            string tapeLabel = topTier ? "顶级录像带" : "普通录像带";
            string rewardLabel = topTier ? "份高价值随机奖励" : "份随机奖励";
            foreach (int amount in new[] { 1, 5, 20, System.Math.Min(total, 50) }.Where(n => n <= total).Distinct().OrderBy(n => n))
            {
                int count = amount;
                yield return new FloatMenuOption("上传 " + count + " 份" + tapeLabel + "，领取 " + count + " " + rewardLabel, () =>
                {
                    Job job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("Muno_UploadRecording"), this);
                    job.count = count;
                    job.thingDefToCarry = MunoRecordingExchange.TapeDef(topTier);
                    pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                });
            }
        }

        //选中上传站时展示普通与顶级录像带库存及操作方式。
        public override string GetInspectString()
        {
            string basic = base.GetInspectString();
            if (!Spawned) return basic;
            int normalTotal = MunoRecordingExchange.AvailableTapeCount(Map, topTier: false);
            int topTotal = MunoRecordingExchange.AvailableTapeCount(Map, topTier: true);
            string detail = "可上传录像带：普通 " + normalTotal + " 份 / 顶级 " + topTotal + " 份"
                + "\n选中殖民者后右键此处，选择上传档位与数量。";
            return basic.NullOrEmpty() ? detail : basic + "\n" + detail;
        }
    }
}
