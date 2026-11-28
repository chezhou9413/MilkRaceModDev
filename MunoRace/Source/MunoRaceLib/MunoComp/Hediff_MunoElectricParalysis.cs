using RimWorld;
using UnityEngine;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //管理电击麻痹累加消退及满百后持续六小时的深度麻痹计时。
    public class Hediff_MunoElectricParalysis : HediffWithComps
    {
        private const int DefaultFullParalysisTicks = 15000;
        private const float DecayPer250Ticks = 0.02f;

        private int fullParalysisTicksLeft = -1;
        private int decayPulseTicks;

        public bool IsFullParalysis => fullParalysisTicksLeft > 0;

        public override bool ShouldRemove
        {
            get
            {
                if (fullParalysisTicksLeft == 0)
                {
                    return true;
                }

                return base.ShouldRemove;
            }
        }

        //在完全麻痹期间显示剩余倒计时，便于抓捕后掌握苏醒时间。
        public override string LabelInBrackets
        {
            get
            {
                if (fullParalysisTicksLeft > 0)
                {
                    return fullParalysisTicksLeft.ToStringTicksToPeriod(allowSeconds: false, shortForm: true);
                }

                return base.LabelInBrackets;
            }
        }

        //累加指定麻痹进度，达到 100% 时锁定六小时完全麻痹状态。
        public void AddParalysis(float amount, int fullDurationTicks)
        {
            if (amount <= 0f)
            {
                return;
            }

            int duration = fullDurationTicks > 0 ? fullDurationTicks : DefaultFullParalysisTicks;
            if (fullParalysisTicksLeft > 0)
            {
                fullParalysisTicksLeft = duration;
                Severity = 1f;
                return;
            }

            Severity = Mathf.Clamp01(Severity + amount);
            if (Severity >= 0.999f)
            {
                Severity = 1f;
                fullParalysisTicksLeft = duration;
            }
        }

        //按当前阶段推进完全麻痹倒计时或未满时的自然消退。
        public override void TickInterval(int delta)
        {
            base.TickInterval(delta);
            if (pawn.Dead)
            {
                return;
            }

            if (fullParalysisTicksLeft > 0)
            {
                Severity = 1f;
                fullParalysisTicksLeft = Mathf.Max(0, fullParalysisTicksLeft - delta);
                return;
            }

            decayPulseTicks += delta;
            if (decayPulseTicks < 250)
            {
                return;
            }

            int steps = decayPulseTicks / 250;
            decayPulseTicks %= 250;
            Severity = Mathf.Max(0f, Severity - DecayPer250Ticks * steps);
        }

        //保存深度麻痹剩余时间与自然消退计时。
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref fullParalysisTicksLeft, "fullParalysisTicksLeft", -1);
            Scribe_Values.Look(ref decayPulseTicks, "decayPulseTicks", 0);
        }
    }
}
