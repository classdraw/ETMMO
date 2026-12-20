using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    /// <summary>UITip 箭头朝向；由屏幕可用空间自动选择，外部无需传入。</summary>
    public enum UITipArrowDirection
    {
        /// <summary>箭头朝上，内容区在箭头下方（提示在目标下侧）。</summary>
        Up = 0,
        /// <summary>箭头朝下，内容区在箭头上方。</summary>
        Down = 1,
        /// <summary>箭头朝左，内容区在箭头右侧。</summary>
        Left = 2,
        /// <summary>箭头朝右，内容区在箭头左侧。</summary>
        Right = 3,
    }

    public static class UITipLayoutHelper
    {
        public const float PanelContentWidth = 200f;
        private const float PaddingHorizontal = 10f;
        private const float PaddingTop = 10f;
        private const float PaddingBottom = 10f;
        private const float TitleDescGap = 4f;
        private const float SeparatorHeight = 6f;
        private const float TargetGap = 4f;
        private const float ScreenEdgePadding = 8f;

        public static void Apply(
            RectTransform rootRect,
            RectTransform panelRect,
            RectTransform arrowRect,
            RectTransform backRect,
            RectTransform separatorRect,
            Text titleText,
            Text descText,
            RectTransform target)
        {
            if (rootRect == null || panelRect == null || target == null)
            {
                return;
            }

            string title = titleText != null ? titleText.text : string.Empty;
            string desc = descText != null ? descText.text : string.Empty;
            bool hasTitle = !string.IsNullOrEmpty(title);
            bool hasDesc = !string.IsNullOrEmpty(desc);

            if (titleText != null)
            {
                titleText.gameObject.SetActive(hasTitle);
            }

            if (separatorRect != null)
            {
                separatorRect.gameObject.SetActive(hasTitle && hasDesc);
            }

            if (descText != null)
            {
                descText.gameObject.SetActive(hasDesc);
            }

            float textWidth = PanelContentWidth - PaddingHorizontal * 2f;
            float titleHeight = hasTitle ? Mathf.Max(CalcTextHeight(titleText, title, textWidth), titleText?.fontSize ?? 14f) : 0f;
            float descHeight = 0f;
            if (hasDesc)
            {
                descHeight = CalcTextHeight(descText, desc, textWidth);
                if (descHeight <= 0f)
                {
                    descHeight = descText != null ? descText.fontSize : 14f;
                }
            }

            float contentHeight = PaddingTop + titleHeight;
            if (hasTitle && hasDesc)
            {
                contentHeight += TitleDescGap + SeparatorHeight + TitleDescGap;
            }
            else if (hasTitle && !hasDesc)
            {
                contentHeight += TitleDescGap;
            }

            if (hasDesc)
            {
                contentHeight += descHeight;
            }

            contentHeight += PaddingBottom;

            Vector2 arrowSize = GetArrowSize(arrowRect);
            Rect targetRect = GetRectInParentSpace(target, rootRect);
            Rect canvasRect = rootRect.rect;

            UITipArrowDirection direction = PickDirection(targetRect, canvasRect, contentHeight, arrowSize, PanelContentWidth);

            LayoutPanelChildren(direction, panelRect, arrowRect, backRect, separatorRect, titleText, descText,
                hasTitle, titleHeight, descHeight, contentHeight, arrowSize);

            Vector2 panelSize = panelRect.sizeDelta;
            Vector2 panelCenter = CalcPanelCenter(direction, targetRect, panelSize);
            panelCenter = ClampPanelCenter(panelCenter, panelSize, canvasRect);

            panelRect.anchoredPosition = panelCenter;
            ClampArrowOnEdge(direction, panelRect, arrowRect, target);
        }

        private static void LayoutPanelChildren(
            UITipArrowDirection direction,
            RectTransform panelRect,
            RectTransform arrowRect,
            RectTransform backRect,
            RectTransform separatorRect,
            Text titleText,
            Text descText,
            bool hasTitle,
            float titleHeight,
            float descHeight,
            float contentHeight,
            Vector2 arrowSize)
        {
            float contentWidth = PanelContentWidth;
            float arrowW = arrowSize.x;
            float arrowH = arrowSize.y;

            float panelW = contentWidth;
            float panelH = contentHeight;
            switch (direction)
            {
                case UITipArrowDirection.Up:
                case UITipArrowDirection.Down:
                    panelH += arrowH;
                    break;
                case UITipArrowDirection.Left:
                case UITipArrowDirection.Right:
                    panelW += arrowW;
                    break;
            }

            panelRect.sizeDelta = new Vector2(panelW, panelH);

            float contentOffsetX = 0f;
            float contentOffsetY = 0f;
            // 内容区在箭头背离目标的一侧（箭头与目标之间无正文）
            if (direction == UITipArrowDirection.Up)
            {
                contentOffsetY = -arrowH * 0.5f;
            }
            else if (direction == UITipArrowDirection.Down)
            {
                contentOffsetY = arrowH * 0.5f;
            }
            else if (direction == UITipArrowDirection.Left)
            {
                contentOffsetX = arrowW * 0.5f;
            }
            else if (direction == UITipArrowDirection.Right)
            {
                contentOffsetX = -arrowW * 0.5f;
            }

            if (backRect != null)
            {
                backRect.anchorMin = new Vector2(0.5f, 0.5f);
                backRect.anchorMax = new Vector2(0.5f, 0.5f);
                backRect.pivot = new Vector2(0.5f, 0.5f);
                backRect.sizeDelta = new Vector2(contentWidth, contentHeight);
                backRect.anchoredPosition = new Vector2(contentOffsetX, contentOffsetY);
            }

            float contentTopLocalY = contentOffsetY + contentHeight * 0.5f;
            float cursorY = contentTopLocalY - PaddingTop;

            if (titleText != null)
            {
                RectTransform titleRect = titleText.rectTransform;
                titleRect.anchorMin = new Vector2(0.5f, 0.5f);
                titleRect.anchorMax = new Vector2(0.5f, 0.5f);
                titleRect.pivot = new Vector2(0.5f, 1f);
                titleRect.sizeDelta = new Vector2(contentWidth - PaddingHorizontal * 2f, titleHeight);
                titleRect.anchoredPosition = new Vector2(contentOffsetX, cursorY);
                if (hasTitle)
                {
                    cursorY -= titleHeight + TitleDescGap;
                }
            }

            if (hasTitle && separatorRect != null)
            {
                separatorRect.anchorMin = new Vector2(0.5f, 0.5f);
                separatorRect.anchorMax = new Vector2(0.5f, 0.5f);
                separatorRect.pivot = new Vector2(0.5f, 0.5f);
                separatorRect.sizeDelta = new Vector2(contentWidth - PaddingHorizontal * 2f, SeparatorHeight);
                separatorRect.anchoredPosition = new Vector2(contentOffsetX, cursorY - SeparatorHeight * 0.5f);
                cursorY -= SeparatorHeight + TitleDescGap;
            }

            if (descText != null)
            {
                RectTransform descRect = descText.rectTransform;
                descRect.anchorMin = new Vector2(0.5f, 0.5f);
                descRect.anchorMax = new Vector2(0.5f, 0.5f);
                descRect.pivot = new Vector2(0.5f, 1f);
                descRect.sizeDelta = new Vector2(contentWidth - PaddingHorizontal * 2f, descHeight);
                descRect.anchoredPosition = new Vector2(contentOffsetX, cursorY);
            }

            if (arrowRect != null)
            {
                arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
                arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
                arrowRect.pivot = new Vector2(0.5f, 0.5f);
                arrowRect.localScale = new Vector3(2f, 2f, 1f);

                // 资源 Arrow_down：0° 朝下；贴目标一侧的棱上，尖端指向目标
                float zRot = direction switch
                {
                    UITipArrowDirection.Up => 180f,
                    UITipArrowDirection.Down => 0f,
                    UITipArrowDirection.Left => -90f,
                    UITipArrowDirection.Right => 90f,
                    _ => 0f,
                };
                arrowRect.localEulerAngles = new Vector3(0f, 0f, zRot);

                Vector2 arrowPos = direction switch
                {
                    UITipArrowDirection.Up => new Vector2(contentOffsetX, panelH * 0.5f - arrowH * 0.5f),
                    UITipArrowDirection.Down => new Vector2(contentOffsetX, -panelH * 0.5f + arrowH * 0.5f),
                    UITipArrowDirection.Left => new Vector2(-panelW * 0.5f + arrowW * 0.5f, contentOffsetY),
                    UITipArrowDirection.Right => new Vector2(panelW * 0.5f - arrowW * 0.5f, contentOffsetY),
                    _ => Vector2.zero,
                };
                arrowRect.anchoredPosition = arrowPos;
            }
        }

        /// <summary>
        /// 默认箭头朝上/朝下；仅当提示框按目标水平居中时会超出左右安全区，才改用左右朝向。
        /// </summary>
        private static UITipArrowDirection PickDirection(Rect targetRect, Rect canvasRect, float contentHeight, Vector2 arrowSize, float contentWidth)
        {
            float needV = contentHeight + arrowSize.y + TargetGap;
            float panelHalfWidth = contentWidth * 0.5f;
            float safeMinX = canvasRect.xMin + ScreenEdgePadding;
            float safeMaxX = canvasRect.xMax - ScreenEdgePadding;
            float anchorX = targetRect.center.x;

            bool wouldClipHorizontally = anchorX - panelHalfWidth < safeMinX || anchorX + panelHalfWidth > safeMaxX;
            if (wouldClipHorizontally)
            {
                return PickHorizontalDirection(targetRect, canvasRect, contentWidth, arrowSize);
            }

            return PickVerticalDirection(targetRect, canvasRect, needV);
        }

        private static UITipArrowDirection PickVerticalDirection(Rect targetRect, Rect canvasRect, float needV)
        {
            float spaceBelow = targetRect.yMin - canvasRect.yMin;
            float spaceAbove = canvasRect.yMax - targetRect.yMax;

            if (spaceBelow >= needV)
            {
                return UITipArrowDirection.Up;
            }

            if (spaceAbove >= needV)
            {
                return UITipArrowDirection.Down;
            }

            return spaceBelow >= spaceAbove ? UITipArrowDirection.Up : UITipArrowDirection.Down;
        }

        private static UITipArrowDirection PickHorizontalDirection(Rect targetRect, Rect canvasRect, float contentWidth, Vector2 arrowSize)
        {
            float needH = contentWidth + arrowSize.x + TargetGap;
            float spaceRightOfTarget = canvasRect.xMax - targetRect.xMax;
            float spaceLeftOfTarget = targetRect.xMin - canvasRect.xMin;
            float distToCanvasCenter = targetRect.center.x - canvasRect.center.x;

            bool preferLeftArrow = distToCanvasCenter < 0f;
            if (preferLeftArrow)
            {
                if (spaceRightOfTarget >= needH)
                {
                    return UITipArrowDirection.Left;
                }

                if (spaceLeftOfTarget >= needH)
                {
                    return UITipArrowDirection.Right;
                }
            }
            else
            {
                if (spaceLeftOfTarget >= needH)
                {
                    return UITipArrowDirection.Right;
                }

                if (spaceRightOfTarget >= needH)
                {
                    return UITipArrowDirection.Left;
                }
            }

            return spaceRightOfTarget >= spaceLeftOfTarget ? UITipArrowDirection.Left : UITipArrowDirection.Right;
        }

        private static Vector2 CalcPanelCenter(UITipArrowDirection direction, Rect targetRect, Vector2 panelSize)
        {
            Vector2 targetCenter = targetRect.center;
            switch (direction)
            {
                case UITipArrowDirection.Up:
                    return new Vector2(targetCenter.x,
                        targetRect.yMin - TargetGap - panelSize.y * 0.5f);
                case UITipArrowDirection.Down:
                    return new Vector2(targetCenter.x,
                        targetRect.yMax + TargetGap + panelSize.y * 0.5f);
                // Left：箭头朝左贴目标右沿，整块在目标右侧
                case UITipArrowDirection.Left:
                    return new Vector2(targetRect.xMax + TargetGap + panelSize.x * 0.5f, targetCenter.y);
                // Right：箭头朝右贴目标左沿，整块在目标左侧
                case UITipArrowDirection.Right:
                    return new Vector2(targetRect.xMin - TargetGap - panelSize.x * 0.5f, targetCenter.y);
                default:
                    return targetCenter;
            }
        }

        private static Vector2 ClampPanelCenter(Vector2 center, Vector2 panelSize, Rect canvasRect)
        {
            float halfW = panelSize.x * 0.5f;
            float halfH = panelSize.y * 0.5f;
            float minX = canvasRect.xMin + ScreenEdgePadding + halfW;
            float maxX = canvasRect.xMax - ScreenEdgePadding - halfW;
            float minY = canvasRect.yMin + ScreenEdgePadding + halfH;
            float maxY = canvasRect.yMax - ScreenEdgePadding - halfH;

            if (minX > maxX)
            {
                center.x = canvasRect.center.x;
            }
            else
            {
                center.x = Mathf.Clamp(center.x, minX, maxX);
            }

            if (minY > maxY)
            {
                center.y = canvasRect.center.y;
            }
            else
            {
                center.y = Mathf.Clamp(center.y, minY, maxY);
            }

            return center;
        }

        private static void ClampArrowOnEdge(
            UITipArrowDirection direction,
            RectTransform panelRect,
            RectTransform arrowRect,
            RectTransform target)
        {
            if (arrowRect == null || target == null)
            {
                return;
            }

            Camera camera = ResolveEventCamera(panelRect);
            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            Vector2 screenTarget = RectTransformUtility.WorldToScreenPoint(camera, worldCenter);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, screenTarget, camera, out Vector2 localTarget);

            float inset = 20f;
            Vector2 panelHalf = panelRect.rect.size * 0.5f;
            switch (direction)
            {
                case UITipArrowDirection.Up:
                case UITipArrowDirection.Down:
                    float clampedX = Mathf.Clamp(localTarget.x, -panelHalf.x + inset, panelHalf.x - inset);
                    arrowRect.anchoredPosition = new Vector2(clampedX, arrowRect.anchoredPosition.y);
                    break;
                case UITipArrowDirection.Left:
                case UITipArrowDirection.Right:
                    float clampedY = Mathf.Clamp(localTarget.y, -panelHalf.y + inset, panelHalf.y - inset);
                    arrowRect.anchoredPosition = new Vector2(arrowRect.anchoredPosition.x, clampedY);
                    break;
            }
        }

        public static Rect GetRectInParentSpace(RectTransform source, RectTransform root)
        {
            Camera camera = ResolveEventCamera(root);
            Vector3[] corners = new Vector3[4];
            source.GetWorldCorners(corners);

            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            Vector2 localMin;
            Vector2 localMax;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, min, camera, out localMin);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, max, camera, out localMax);

            float xMin = Mathf.Min(localMin.x, localMax.x);
            float xMax = Mathf.Max(localMin.x, localMax.x);
            float yMin = Mathf.Min(localMin.y, localMax.y);
            float yMax = Mathf.Max(localMin.y, localMax.y);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static Camera ResolveEventCamera(RectTransform rect)
        {
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return null;
            }

            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return null;
            }

            return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }

        private static float CalcTextHeight(Text text, string content, float width)
        {
            if (text == null || string.IsNullOrEmpty(content))
            {
                return 0f;
            }

            width = Mathf.Max(width, 1f);
            TextGenerator generator = new TextGenerator();
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(width, 0f));
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.updateBounds = true;
            return generator.GetPreferredHeight(content, settings);
        }

        private static Vector2 GetArrowSize(RectTransform arrowRect)
        {
            if (arrowRect == null)
            {
                return new Vector2(34f, 20f);
            }

            Rect rect = arrowRect.rect;
            Vector3 scale = arrowRect.localScale;
            return new Vector2(rect.width * Mathf.Abs(scale.x), rect.height * Mathf.Abs(scale.y));
        }
    }
}