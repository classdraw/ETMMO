namespace ET.Client
{
    [Event(SceneType.StateSync)]
    public class SceneChangeFinish_RemoveLoading: AEvent<Scene, SceneChangeFinish>
    {
        protected override async ETTask Run(Scene root, SceneChangeFinish args)
        {
            await UIHelper.Remove(root, UIType.UILoading);
        }
    }
}

