namespace ET.Client
{
    /// <summary>断线时解除进图/切场景中的 ObjectWait，避免一直停在 Loading。</summary>
    [Event(SceneType.StateSync)]
    public class SessionDisposeNotify_CancelSceneChangeWait : AEvent<Scene, SessionDisposeNotify>
    {
        protected override async ETTask Run(Scene root, SessionDisposeNotify args)
        {
            ObjectWait objectWait = root.GetComponent<ObjectWait>();
            if (objectWait == null)
            {
                await ETTask.CompletedTask;
                return;
            }

            objectWait.Notify(new Wait_CreateMyUnit { Error = WaitTypeError.Cancel });
            objectWait.Notify(new Wait_SceneChangeFinish { Error = WaitTypeError.Cancel });
            await ETTask.CompletedTask;
        }
    }
}