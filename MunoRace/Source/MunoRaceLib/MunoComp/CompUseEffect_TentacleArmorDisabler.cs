using MunoRaceLib.MunoDefRef;
using RimWorld;
using Verse;

namespace MunoRaceLib.MunoComp
{
    //将触手动力甲解除限制并转化为狂乱触手甲套装。
    public class CompUseEffect_TentacleArmorDisabler : CompUseEffect
    {
        //校验使用者是否已经穿着可转化的触手动力甲。
        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            if (p?.apparel == null)
            {
                return "必须由穿着触手动力甲的角色使用。";
            }

            Apparel armor = FindTentacleArmor(p);
            if (armor == null)
            {
                return "需要先穿着触手动力甲。";
            }

            return true;
        }

        //执行触手动力甲转化，并销毁本次使用的解除装置。
        public override void DoEffect(Pawn usedBy)
        {
            Apparel armor = FindTentacleArmor(usedBy);
            if (armor == null)
            {
                Messages.Message("需要先穿着触手动力甲。", usedBy, MessageTypeDefOf.RejectInput, false);
                return;
            }

            TransformArmor(usedBy, armor);
            Messages.Message("触手动力甲已解除限制，转化为狂乱触手甲。", usedBy, MessageTypeDefOf.PositiveEvent, false);
            parent.Destroy(DestroyMode.Vanish);
        }

        //在当前穿戴列表中查找待转化的触手动力甲本体。
        private Apparel FindTentacleArmor(Pawn pawn)
        {
            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                if (apparel.def == MunoDefDataRef.MunoRace_Apparel_Tentaclearmor)
                {
                    return apparel;
                }
            }

            return null;
        }

        //将原动力甲替换为狂乱触手甲本体与头部件，并继承必要状态。
        private void TransformArmor(Pawn wearer, Apparel apparel)
        {
            Thing newThing = ThingMaker.MakeThing(MunoDefDataRef.MunoRace_Apparel_Tentaclefrenzyarmor, apparel.Stuff);
            Thing headThing = ThingMaker.MakeThing(MunoDefDataRef.MunoRace_Apparel_TentaclefrenzyarmorHead, apparel.Stuff);
            newThing.HitPoints = newThing.MaxHitPoints;
            headThing.HitPoints = headThing.MaxHitPoints;

            CompQuality oldQuality = apparel.TryGetComp<CompQuality>();
            CompQuality newQuality = newThing.TryGetComp<CompQuality>();
            if (oldQuality != null && newQuality != null)
            {
                newQuality.SetQuality(oldQuality.Quality, ArtGenerationContext.Colony);
            }

            CompQuality newHeadQuality = headThing.TryGetComp<CompQuality>();
            if (oldQuality != null && newHeadQuality != null)
            {
                newHeadQuality.SetQuality(oldQuality.Quality, ArtGenerationContext.Colony);
            }

            Comp_GalactogenStorageArmor oldStorage = apparel.GetComp<Comp_GalactogenStorageArmor>();
            Comp_GalactogenStorageArmor newStorage = newThing.TryGetComp<Comp_GalactogenStorageArmor>();
            if (oldStorage != null && newStorage != null && oldStorage.SlotCount > 0)
            {
                newStorage.AddSlot(oldStorage.SlotCount);
            }

            //先解锁与狂乱头部冲突的既有头饰，避免强制穿戴失败丢失头部。
            for (int i = wearer.apparel.WornApparel.Count - 1; i >= 0; i--)
            {
                Apparel existing = wearer.apparel.WornApparel[i];
                if (existing != apparel && !ApparelUtility.CanWearTogether(headThing.def, existing.def, wearer.RaceProps.body) && wearer.apparel.IsLocked(existing))
                {
                    wearer.apparel.Unlock(existing);
                }
            }

            wearer.apparel.Remove(apparel);
            wearer.apparel.Wear((Apparel)newThing, false, true);
            wearer.apparel.Wear((Apparel)headThing, true, true);
            apparel.Destroy();
        }
    }
}
