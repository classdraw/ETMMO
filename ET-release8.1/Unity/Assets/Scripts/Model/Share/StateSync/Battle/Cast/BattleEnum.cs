namespace ET
{
    /// <summary>
    /// CastConfig.Type：普通技能施法期间客户端拦截寻路；位移技能允许同步路径移动。
    /// </summary>
    public enum CastType : byte
    {
        Normal = 1,
        Displacement = 2,
    }

    public enum SelectType:byte
    {
        Self=0,//自身
        FriendlyTarget=1,//友方目标
        EnemyTarget=2,//敌方目标
        Position=3,//坐标 客户端传入
        ExternalTarget=4,//外部传入目标
    }
    //前端选逻辑处理，服务器input入口判断
    public enum DisplaySelectType:byte
    {
        Self=0,//自身
        FriendlyTarget=1,//友方目标 一个cast
        EnemyTarget=2,//敌方目标 一个cast
        All=3,//都可以 一个cast都会执行 可能打自己人
        CampBranch=4,//阵营分支，有两个cast  自己人是第一个人  敌人是第二个cast
    }
    
    public enum ShapeType:byte
    {
        //选的是啥就是啥，一个单位不做筛选 需要判断距离 合法性  0,5000
        //5000/1000f为距离
        Single=0,
        //一个圈    1,1500,3,0
        //1500需要除以1000表示距离 |3表示人数|0 SelectCampType
        Circle=1,
        //需要通过参数判断正矩形还是斜的矩形  2,2000,3000,1,2,0
        //2000是长需要除以1000|3000是高需要除以1000|0表示正矩形，1表示斜的（施法者和目标点方向的矩形）|2表示人数|0 SelectCampType
        Rectangle=2,
        // 3,0,30000,3,0
        //0角色朝向的角度 1角色到目标点朝向角度 |30角度范围/1000f|3表示人数|0 SelectCampType
        Fan=3,//扇形
    }

    public enum SelectCampType:byte
    {
        Ally=0,//盟友
        Hostile=1,//敌人
    }

    /// <summary>
    /// 常规地图静态阵营 Id，用于 <see cref="FactionKeyType.Static"/>。
    /// </summary>
    public enum CampType:byte
    {
        CampA = 1, // 玩家/友方统一阵营（安全区、常规图）
        CampB = 2, // 怪物阵营（常规图、PK 图）
    }

    
    /// <summary>
    /// 队伍人数上限（自由PK小队伍）
    /// </summary>
    public static class TeamConst
    {
        public const int MaxMemberCount = 5;
    }

    //客户端绑定骨骼位置
    public enum BindBoneType : byte
    {
        Body=0,
        Head=1,
        Foot=2,
        LeftHand=3,
        RightHand=4,
    }

    //战斗元素属性
    public enum ElementType : byte
    {
        Neutral=0,//中性
        Fire=1,//火
        Water=2,//水
        Wind=3,//风
        Land=4,//地面
        Poison=5,//毒
        Sacred=6,//圣
        Darkness=7,//黑暗
        Memorization=8,//念
        Undead=9,//不死
    }

    //技能状态
    public enum SkillStatusType:byte
    {
        New=0,
        Init=1,
        Running=2,
        Finish=3
    }

    /// <summary>
    /// MoveToTarget ActionsParam[0]。异常（无输入、无目标等）一律走 Forward。
    /// ActionsParam[1]：每步距离（毫米）。ActionsParam[2]：<see cref="MoveToTargetNavSnap"/>，缺省为 Straight。
    /// ActionsParam[3]：可选，步进后范围（毫米），0 不触发。ActionsParam[4]：可选，范围内对每个新目标执行的 Damage ActionsConfig Id。
    /// ActionsParam[5]：可选，<see cref="SelectCampType"/>，缺省 Hostile。
    /// </summary>
    public enum MoveToTargetMode : byte
    {
        Input = 0,   // InputUnitId 存在则追单位，否则朝 InputPos
        Forward = 1, // 朝自身 Forward
        Target = 2,  // CollectActionTargets 当前目标
    }

    /// <summary>
    /// MoveToTarget ActionsParam[2]；HitFlyTarget ActionsParam[3]（可选）：落点是否贴 NavMesh 并射线截断遇障。
    /// </summary>
    public enum MoveToTargetNavSnap : byte
    {
        Straight = 0,    // 直线落点，可穿墙（子弹常用）
        SnapNavMesh = 1, // Recast 贴地，不穿墙（玩家/怪物技能位移常用）
    }

    /// <summary>
    /// CastBullet ActionsParam[1]：子弹生成位置。
    /// </summary>
    public enum CastBulletSpawnOrigin : byte
    {
        Caster = 0, // 施法者当前位置（默认）
        Input = 1,  // InputUnitId 有效则用该单位坐标，否则 InputPos
    }

    /// <summary>
    /// 伤害 ActionsParam[1]。ActionsParam[0] 属性，ActionsParam[2] Func 编号，其后为公式参数；500 末项 sign，501 为 每级固加 + 末项 sign。
    /// </summary>
    public enum DamageAttackType : byte
    {
        Physical = 0,
        Magic = 1,
    }

    /// <summary>
    /// Attract ActionsParam[1]：吸引中心点。
    /// ActionsParam[0] 步长(mm)；ActionsParam[2] 可选，停止吸引距离(mm)，缺省为 0。
    /// </summary>
    public enum AttractCenterOrigin : byte
    {
        Caster = 0,     // 施法者位置（原逻辑）
        InputPos = 1,   // Cast/Bullet 的 InputPos
    }
}

