namespace MunoRaceLib.MunoWorld
{
    //定义后勤料理试吃页的选项和对白。
    public static class MunoLogisticsCuisinePageView
    {
        //表示后勤料理页面在本帧触发的用户动作。
        public enum PageAction
        {
            None,
            RequestCuisine,
            RefuseCuisine,
            FeedbackDelicious,
            FeedbackOrdinary,
            FeedbackAwful,
            Close
        }

        //返回后勤管理员初次提出料理试吃邀请的文本。
        public static string DialogueForState(MunoLogisticsCuisineState state)
        {
            switch (state)
            {
                case MunoLogisticsCuisineState.AwaitingTaste:
                    return MunoLogisticsCuisineText.AwaitingTasteText;
                case MunoLogisticsCuisineState.PendingFeedback:
                    return MunoLogisticsCuisineText.PendingFeedbackText;
                case MunoLogisticsCuisineState.Cooldown:
                    return MunoLogisticsCuisineText.CooldownText;
                default:
                    return MunoLogisticsCuisineText.RequestText;
            }
        }
    }
}
