using System;

using UnityEngine;

namespace ET.Client
{
	[ComponentOf(typeof(Scene))]
	public class OperaComponent: Entity, IAwake, IUpdate
    {
        public Vector3 ClickPoint;

        /// <summary>右键寻路 / 左键取消选中：仅 Ground 层 Trigger（逻辑射线，无物理碰撞）。</summary>
	    public int mapMask;

        /// <summary>左键点选单位：仅 Role 层 Trigger（逻辑射线，无物理碰撞）。</summary>
        public int roleMask;

        /// <summary>当前点选目标 Unit.Id；0 表示无目标。</summary>
        public long TargetUnitId;
    }
}
