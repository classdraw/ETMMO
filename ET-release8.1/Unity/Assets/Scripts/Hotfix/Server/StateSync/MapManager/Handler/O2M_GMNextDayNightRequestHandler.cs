namespace ET.Server
{
    [MessageHandler(SceneType.MapManager)]
    [FriendOfAttribute(typeof(ET.Server.DayNightComponent))]
    public class O2M_GMNextDayNightRequestHandler : MessageHandler<Scene, O2M_GMNextDayNightRequest, M2O_GMNextDayNightResponse>
    {
        protected override async ETTask Run(Scene scene, O2M_GMNextDayNightRequest request, M2O_GMNextDayNightResponse response)
        {
            DayNightComponent dayNight = scene.GetComponent<DayNightComponent>();
            if (dayNight == null)
            {
                response.Error = ErrorCode.ERR_EnterMapError;
                response.Message = "DayNightComponent 未找到";
                return;
            }

            dayNight.AdvancePhase("GM");
            response.Error = ErrorCode.ERR_Success;
            response.DayNightValue = dayNight.DayNightValue;
            response.GameDayTimeSeconds = dayNight.GetCurrentGameDayTimeSeconds();
            response.TotalCycleMilliseconds = dayNight.TotalCycleMilliseconds;
            response.Message =
                $"已切换昼夜时段 -> {(DayNightPhase)dayNight.DayNightValue} {DayNightCycleHelper.FormatGameTime(response.GameDayTimeSeconds)}";
            await ETTask.CompletedTask;
        }
    }
}