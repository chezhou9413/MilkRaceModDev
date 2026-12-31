using Verse;

namespace MunoRaceLib.MunoComp
{
    //配置激光炮的锥角、伤害、穿透和浓浆消耗。
    public class VerbProperties_MunoRadiationCone : VerbProperties
    {
        public float coneAngleDegrees = 22f;
        public int damageAmount = 25;
        public float armorPenetration = 0.8f;
        public int storageCost = 1;
        public DamageDef damageDef;
    }
}
