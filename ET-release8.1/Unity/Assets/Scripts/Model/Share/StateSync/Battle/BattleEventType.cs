namespace ET
{
    #region 技能
    //技能开始
    public struct CastStart
    {
        public long CastId;
        public long CasterId;
        public int CasterConfigId;

        /// <summary>0 表示视图层使用 Cast 表 TotalTime。</summary>
        public int PlayDurationMs;

        /// <summary>动态时间轴本次随机命中段数；0 表示非动态或未下发。</summary>
        public int RuntimeHitCount;

        /// <summary>坐标施法落点（与 M2C_CastStart.InputPos 一致）。</summary>
        public Unity.Mathematics.float3 InputPos;
    }
    
    //技能命中
    public struct CastHit
    {
        public long CastId;
        public long CasterId;
        public long TargetId;
        public int HitIndex;
        public bool IsSelf;

        /// <summary>施法表 Id；Finish 后 ClientCast 可能已销毁，表现层勿只依赖 ClientCast.ConfigId。</summary>
        public int CastConfigId;

        /// <summary>坐标施法落点（与 ClientCast.InputPos 一致）。</summary>
        public Unity.Mathematics.float3 InputPos;

        /// <summary>动态时间轴命中段数；0 表示使用 Cast 表静态 HitEffect。</summary>
        public int RuntimeHitCount;
    }
    
    //技能结束
    public struct CastFinish
    {
        public long CastId;
        public long CasterId;
    }
    //技能服务器判定释放失败
    public struct CastError
    {
        public long CasterId;
    }

    //技能打断
    public struct CastBreak
    {
        public long CastId;
        public long CasterId;
    }

    //战斗结果飘字
    public struct BattleResult
    {
        public long AttackerId;
        public long TargetId;
        public long Damage;
        public bool IsCrit;
    }

    //假子弹
    public struct CastEmptyBullet
    {
        public Unit BulletUnit;
        public Unit Caster;
        public Unit Target;
        public int EffectConfigId;
        public int FlyTimeMs;
    }


    public struct BuffAdd
    {
        public Unit Unit;
        public long BuffId;
        public int BuffConfigId;
    }

    public struct BuffRemove
    {
        public Unit Unit;
        public long BuffId;
    }

    public struct BuffTick
    {
        public Unit Unit;
        public long BuffId;
    }

    public struct BuffUpdate
    {
        public Unit Unit;
        public long BuffId;
        public int BuffConfigId;
    }

    public struct CoolDownChange
    {
        public Unit Unit;
        public int SkillConfigId;
        public long CoolDownEndTime;
        public long CoolDownStartTime;
    }
    #endregion
}

