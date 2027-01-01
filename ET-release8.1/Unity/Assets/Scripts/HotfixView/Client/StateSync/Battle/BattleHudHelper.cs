using UnityEngine;
using XEngine.Hud;

namespace ET.Client
{
    public static class BattleHudHelper
    {
        public static void ShowBattleResultNumber(Unit target, long damage, bool isCrit)
        {
            if (target == null || target.IsDisposed || damage == 0)
            {
                return;
            }

            GameObjectComponent gameObjectComponent = target.GetComponent<GameObjectComponent>();
            Transform transform = gameObjectComponent?.GameObject?.transform;
            if (transform == null)
            {
                return;
            }

            Enum_NumberRender_Type renderType;
            if (damage < 0)
            {
                renderType = isCrit ? Enum_NumberRender_Type.HUD_SHOW_HP_Crit : Enum_NumberRender_Type.HUD_SHOW_HP_HURT;
            }
            else
            {
                renderType = Enum_NumberRender_Type.HUD_SHOW_HP_ADD;
            }

            HudNumberRender.GetInstance().ShowHurtNumber(transform, renderType, (int)damage, true);
        }

        /// <summary>特殊色跳字：specialColorIndex 为 1～3，与 HUD 面板 SpecialColor1/2/3 对应。</summary>
        public static void ShowSpecialNumber(Unit target, int number, int specialColorIndex = 1)
        {
            if (target == null || target.IsDisposed || number == 0)
            {
                return;
            }

            GameObjectComponent gameObjectComponent = target.GetComponent<GameObjectComponent>();
            Transform transform = gameObjectComponent?.GameObject?.transform;
            if (transform == null)
            {
                return;
            }

            Enum_NumberRender_Type renderType = HudNumberRender.SpecialColorIndexToRenderType(specialColorIndex);
            HudNumberRender.GetInstance().ShowHurtNumber(transform, renderType, number, true);
        }

        /// <summary>动态时间轴（Type=1）施法时展示本次随机命中段数，仅己方单位。</summary>
        public static void TryShowDynamicTimelineRandomHitCount(Scene scene, Unit caster, CastConfig castConfig, int runtimeHitCount)
        {
            if (scene == null || caster == null || caster.IsDisposed || castConfig == null)
            {
                return;
            }

            if (!caster.IsMyUnit(scene))
            {
                return;
            }

            if (!CastDynamicTimelineHelper.IsRandomTimeline(castConfig) || runtimeHitCount <= 0)
            {
                return;
            }

            ShowSpecialNumber(caster, runtimeHitCount, CastDynamicTimelineHelper.DynamicTimelineTipSpecialColorIndex);
        }
    }
}
