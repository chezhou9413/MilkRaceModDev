using Verse;

namespace MunoRaceLib.MunoComp
{
    //标识武器加强模块适用的枪械大类。
    public enum MunoWeaponModuleCategory
    {
        Ballistic,
        Electromagnetic,
        Laser
    }

    //挂载在武器加强模块物品上的属性扩展，定义适用类型与各项倍率调整。
    public class MunoWeaponModuleExtension : DefModExtension
    {
        public MunoWeaponModuleCategory requiredCategory = MunoWeaponModuleCategory.Ballistic;
        public string shortTag = "强化模块";
        public float damageFactor = 1f;
        public float armorPenetrationFactor = 1f;
        public float cooldownFactor = 1f;
        public float burstTickFactor = 1f;
        public float accuracyFactor = 1f;
    }
}
