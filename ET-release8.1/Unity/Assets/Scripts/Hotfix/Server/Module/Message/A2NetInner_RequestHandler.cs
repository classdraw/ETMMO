using System.Collections.Generic;

namespace ET.Server
{
    [MessageHandler(SceneType.NetInner)]
    [FriendOfAttribute(typeof(ET.Server.ProcessOuterSender))]
    public class A2NetInner_RequestHandler : MessageHandler<Scene, A2NetInner_Request, A2NetInner_Response>
    {
        protected override async ETTask Run(Scene root, A2NetInner_Request request, A2NetInner_Response response)
        {
            if (request.MessageObject == null)
            {
                response.Error = ErrorCore.ERR_RpcFail;
                Log.Error("[NetInner] A2NetInner_Request.MessageObject 为空");
                return;
            }

            ProcessOuterSender outerSender = root.GetComponent<ProcessOuterSender>();
            if (outerSender == null || outerSender.AService == null)
            {
                response.Error = ErrorCore.ERR_RpcFail;
                Log.Error("[NetInner] ProcessOuterSender 未就绪，无法跨进程 Call（请先启动 Process=1 游戏服）");
                return;
            }

            int rpcId = request.RpcId;
            IResponse res = await outerSender.Call(request.ActorId, request.MessageObject, false);
            res.RpcId = rpcId;
            response.MessageObject = res;
        }
    }
}