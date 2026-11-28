using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //使用武器加强模块并将其安装到角色当前装备的适配主武器上。
    public class CompUseEffect_InstallWeaponModule : CompUseEffect
    {
        //使用前检查角色是否手持支持该模块的缪诺远程武器。
        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            ThingWithComps weapon = p?.equipment?.Primary;
            if (weapon == null)
            {
                return "需要先装备适配的缪诺远程武器。";
            }

            Comp_MunoWeaponModule moduleComp = weapon.GetComp<Comp_MunoWeaponModule>();
            if (moduleComp == null)
            {
                return "当前主武器不支持安装缪诺加强模块。";
            }

            if (!moduleComp.CanInstall(parent.def, out string failReason))
            {
                return failReason;
            }

            return true;
        }

        //将模块安装到主武器上并消耗单个模块物品。
        public override void DoEffect(Pawn usedBy)
        {
            ThingWithComps weapon = usedBy?.equipment?.Primary;
            Comp_MunoWeaponModule moduleComp = weapon?.GetComp<Comp_MunoWeaponModule>();
            string failReason = null;
            if (moduleComp == null || !moduleComp.CanInstall(parent.def, out failReason))
            {
                Messages.Message(failReason ?? "无法安装该武器模块。", usedBy, MessageTypeDefOf.RejectInput, false);
                return;
            }

            moduleComp.InstallModule(parent.def, usedBy);
            Messages.Message("已为" + weapon.LabelShort + "安装" + parent.def.label + "。", usedBy, MessageTypeDefOf.PositiveEvent, false);
            parent.SplitOff(1).Destroy(DestroyMode.Vanish);
        }
    }
}
