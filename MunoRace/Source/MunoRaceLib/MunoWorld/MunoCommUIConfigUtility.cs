using Verse;

namespace MunoRaceLib.MunoWorld
{
    //读取通讯终端使用的立绘配置。
    public static class MunoCommUIConfigUtility
    {
        private const string ConfigDefName = "Muno_CommUIConfig";

        //返回首页立绘配置。
        public static MunoCommPortraitLayout HomePortrait()
        {
            return Config()?.homePortrait;
        }

        //返回和亲页立绘配置。
        public static MunoCommPortraitLayout MarriagePortrait()
        {
            return Config()?.marriagePortrait;
        }

        //查找通讯界面的配置定义。
        private static MunoCommUIConfigDef Config()
        {
            return DefDatabase<MunoCommUIConfigDef>.GetNamedSilentFail(ConfigDefName);
        }
    }
}
