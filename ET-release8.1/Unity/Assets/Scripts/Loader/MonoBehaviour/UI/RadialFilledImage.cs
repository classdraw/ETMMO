using UnityEngine;
using UnityEngine.UI;

namespace GameLogic
{
    /// <summary>
    /// 技能冷却用：Radial360 按圆心扇形裁切（内置 Image Filled 按方框切，圆盘 mask 常看起来“Fill 不动”）。
    /// </summary>
    [AddComponentMenu("UI/Radial Filled Image", 12)]
    public class RadialFilledImage : Image
    {
        private static readonly float[] OriginAnglesRad = { -Mathf.PI * 0.5f, 0f, Mathf.PI * 0.5f, Mathf.PI };

        public override bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (type == Type.Filled && fillMethod == FillMethod.Radial360)
            {
                return RadialHit(screenPoint, eventCamera);
            }

            return base.IsRaycastLocationValid(screenPoint, eventCamera);
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (type == Type.Filled && fillMethod == FillMethod.Radial360 && sprite != null && fillAmount > 0.0001f)
            {
                GenerateCircularRadial360(toFill);
                return;
            }

            base.OnPopulateMesh(toFill);
        }

        private bool RadialHit(Vector2 screenPoint, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local))
            {
                return false;
            }

            Rect rect = rectTransform.rect;
            Vector2 center = rect.center;
            Vector2 delta = local - center;
            float radius = 0.5f * Mathf.Min(rect.width, rect.height);
            if (delta.sqrMagnitude > radius * radius)
            {
                return false;
            }

            float angle = Mathf.Atan2(delta.y, delta.x);
            float start = OriginAnglesRad[Mathf.Clamp(fillOrigin, 0, 3)];
            float sweep = fillAmount * Mathf.PI * 2f * (fillClockwise ? 1f : -1f);
            return AngleInSweep(angle, start, sweep);
        }

        private static bool AngleInSweep(float angle, float start, float sweep)
        {
            float end = start + sweep;
            if (sweep >= 0f)
            {
                return NormalizeAngle(angle - start) <= NormalizeAngle(end - start);
            }

            return NormalizeAngle(start - angle) <= NormalizeAngle(start - end);
        }

        private static float NormalizeAngle(float radians)
        {
            radians %= Mathf.PI * 2f;
            if (radians < 0f)
            {
                radians += Mathf.PI * 2f;
            }

            return radians;
        }

        private void GenerateCircularRadial360(VertexHelper vh)
        {
            vh.Clear();
            Sprite drawSprite = sprite;
            if (drawSprite == null)
            {
                return;
            }

            Vector4 outer = UnityEngine.Sprites.DataUtility.GetOuterUV(drawSprite);
            Rect rect = GetPixelAdjustedRect();
            Vector2 center = rect.center;
            float radius = 0.5f * Mathf.Min(rect.width, rect.height);

            int origin = Mathf.Clamp(fillOrigin, 0, 3);
            float startAngle = OriginAnglesRad[origin];
            float sweepSign = fillClockwise ? 1f : -1f;
            int segments = 64;
            int steps = Mathf.Max(2, Mathf.CeilToInt(segments * fillAmount));

            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;

            vertex.position = center;
            vertex.uv0 = new Vector2((outer.x + outer.z) * 0.5f, (outer.y + outer.w) * 0.5f);
            int centerIndex = 0;
            vh.AddVert(vertex);

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / segments * fillAmount;
                float angle = startAngle + sweepSign * t * Mathf.PI * 2f;
                Vector2 position = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                float u = Mathf.InverseLerp(rect.xMin, rect.xMax, position.x);
                float v = Mathf.InverseLerp(rect.yMin, rect.yMax, position.y);
                vertex.position = position;
                vertex.uv0 = new Vector2(Mathf.Lerp(outer.x, outer.z, u), Mathf.Lerp(outer.y, outer.w, v));
                vh.AddVert(vertex);
            }

            for (int i = 1; i <= steps; i++)
            {
                vh.AddTriangle(centerIndex, i, i + 1);
            }
        }
    }
}