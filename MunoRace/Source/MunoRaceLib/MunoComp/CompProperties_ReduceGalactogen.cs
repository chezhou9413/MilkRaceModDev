using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp;

//退化药水按增幅阶段计量，不依赖各阶段之间的严重度差值。
public sealed class CompProperties_ReduceGalactogen : CompProperties_UseEffect
{
    public int stagesToRemove = 1;

    //由原版物品使用流程调用退化效果。
    public CompProperties_ReduceGalactogen()
    {
        compClass = typeof(CompUseEffect_ReduceGalactogen);
    }

    //退化量必须为正，避免错误配置反向提升增幅。
    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (stagesToRemove < 1) yield return $"{parentDef.defName} 的 stagesToRemove 必须大于零。";
    }
}
