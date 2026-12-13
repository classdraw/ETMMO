namespace ET.Server
{
    [MessageLocationHandler(SceneType.Map)]
    public class C2M_GMNextDayNightHandler : MessageLocationHandler<Unit, C2M_GMNextDayNight, M2C_GMNextDayNight>
    {
        protected override async ETTask Run(Unit unit, C2M_GMNextDayNight request, M2C_GMNextDayNight response)
        {
            (int error, int dayNightValue, int gameDayTimeSeconds, int totalCycleMs, string message) =
                await MapManagerHelper.GMNextDayNightAsync(unit.Scene());
            response.Error = error;
            response.DayNightValue = dayNightValue;
            response.GameDayTimeSeconds = gameDayTimeSeconds;
            response.TotalCycleMilliseconds = totalCycleMs;
            response.Message = message;
        }
    }
}