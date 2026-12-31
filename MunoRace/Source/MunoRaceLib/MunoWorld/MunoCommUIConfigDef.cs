using Verse;

namespace MunoRaceLib.MunoWorld
{
    //配置通讯首页和和亲页的立绘。
    public class MunoCommUIConfigDef : Def
    {
        public MunoCommPortraitLayout homePortrait;
        public MunoCommPortraitLayout marriagePortrait;
    }

    //指定立绘贴图、偏移和缩放比例。
    public class MunoCommPortraitLayout
    {
        public string texPath;
        public float imageOffsetX;
        public float imageOffsetY;
        public float imageScale;
    }
}
