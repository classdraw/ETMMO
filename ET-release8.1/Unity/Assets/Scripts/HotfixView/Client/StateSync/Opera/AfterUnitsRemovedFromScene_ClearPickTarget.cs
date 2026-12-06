namespace ET.Client
{
    [Event(SceneType.Current)]
    public class AfterUnitsRemovedFromScene_ClearPickTarget : AEvent<Scene, AfterUnitsRemovedFromScene>
    {
        protected override async ETTask Run(Scene scene, AfterUnitsRemovedFromScene args)
        {
            scene.GetComponent<OperaComponent>()?.ClearTargetIfUnavailable();
            await ETTask.CompletedTask;
        }
    }
}