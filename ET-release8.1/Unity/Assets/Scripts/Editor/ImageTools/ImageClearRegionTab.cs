using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ET
{
    /// <summary>在预览图上框选矩形，清除该区域内全部 RGBA（透明）。</summary>
    [Serializable]
    public sealed class ImageClearRegionTab
    {
        private const float MaxPreviewSize = 480f;

        [SerializeField] private Texture2D sourceTexture;
        private Color[] workingPixels;
        [SerializeField] private int textureWidth;
        [SerializeField] private int textureHeight;
        [SerializeField] private bool hasUnsavedChanges;

        [SerializeField] private Rect selectionPixels = new Rect(0f, 0f, 0f, 0f);
        [SerializeField] private bool hasSelection;

        private Texture2D previewTexture;
        private bool previewRectValid;
        private float previewScale = 1f;

        private bool isDragging;
        private Vector2 dragStartPixel;
        private Vector2 dragCurrentPixel;

        public void OnEnable()
        {
            RestorePreviewIfNeeded();
        }

        public void OnGUI(EditorWindow host)
        {
            RestorePreviewIfNeeded();

            EditorGUILayout.HelpBox(
                "从 Project 把 PNG 拖到下方预览区（或拖到「图片」栏），在预览上按住左键框选矩形，点「清除选区 RGBA」。\n" +
                "可多次框选；确认无误后点「保存到原图」写回磁盘。仅改当前这张图，无批量。",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            var nextSource = (Texture2D)EditorGUILayout.ObjectField("图片", sourceTexture, typeof(Texture2D), false);
            if (EditorGUI.EndChangeCheck())
            {
                TryLoadSource(nextSource, true);
            }

            string assetPath = GetAssetPath();
            if (sourceTexture != null && string.IsNullOrEmpty(assetPath))
            {
                EditorGUILayout.HelpBox("请使用 Project 面板内 Assets 下的纹理（需有资源路径）。", MessageType.Warning);
            }
            else if (!string.IsNullOrEmpty(assetPath))
            {
                EditorGUILayout.LabelField("路径", assetPath, EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField("尺寸", $"{textureWidth} × {textureHeight}");
                if (hasUnsavedChanges)
                {
                    EditorGUILayout.LabelField("状态", "有未保存修改", EditorStyles.boldLabel);
                }

                if (hasSelection)
                {
                    EditorGUILayout.LabelField("选区方位（对照预览）", DescribeSelectionQuadrant());
                }
            }

            EditorGUILayout.Space(6f);
            DrawSelectionFields();

            EditorGUILayout.Space(4f);
            using (new EditorGUI.DisabledScope(workingPixels == null || !hasSelection))
            {
                if (GUILayout.Button("清除选区 RGBA", GUILayout.Height(30f)))
                {
                    ClearSelectionPixels();
                }
            }

            using (new EditorGUI.DisabledScope(workingPixels == null || !hasUnsavedChanges || string.IsNullOrEmpty(assetPath)))
            {
                if (GUILayout.Button("保存到原图", GUILayout.Height(34f)))
                {
                    SaveToSourceFile();
                }
            }

            using (new EditorGUI.DisabledScope(workingPixels == null))
            {
                if (GUILayout.Button("从磁盘重新加载", GUILayout.Height(24f)))
                {
                    ReloadFromDisk();
                }
            }

            DrawPreview(host);
        }

        private void RestorePreviewIfNeeded()
        {
            if (sourceTexture == null)
            {
                return;
            }

            if (previewTexture != null && workingPixels != null)
            {
                return;
            }

            TryLoadSource(sourceTexture, false);
        }

        public void OnDisable()
        {
            DestroyPreview();
        }

        private void DrawSelectionFields()
        {
            EditorGUILayout.LabelField("选区（像素，原点左下）", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(workingPixels == null))
            {
                EditorGUI.BeginChangeCheck();
                float x = EditorGUILayout.IntField("X", Mathf.RoundToInt(selectionPixels.x));
                float y = EditorGUILayout.IntField("Y", Mathf.RoundToInt(selectionPixels.y));
                float w = EditorGUILayout.IntField("宽", Mathf.RoundToInt(selectionPixels.width));
                float h = EditorGUILayout.IntField("高", Mathf.RoundToInt(selectionPixels.height));
                if (EditorGUI.EndChangeCheck())
                {
                    selectionPixels = ClampSelection(new Rect(x, y, w, h));
                    hasSelection = selectionPixels.width > 0f && selectionPixels.height > 0f;
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("清空选区框"))
                    {
                        hasSelection = false;
                        selectionPixels = new Rect(0f, 0f, 0f, 0f);
                    }
                }
            }
        }

        private void DrawPreview(EditorWindow host)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("预览", EditorStyles.boldLabel);

            if (previewTexture == null)
            {
                Rect dropRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.MinHeight(220f), GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(dropRect, new Color(0.18f, 0.18f, 0.18f, 1f));
                    GUI.Label(
                        dropRect,
                        "将 Project 中的 PNG 拖放到此处预览",
                        new GUIStyle(EditorStyles.largeLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.gray } });
                }

                HandleTextureDragDrop(dropRect, host);
                previewRectValid = false;
                return;
            }

            EditorGUILayout.LabelField(
                "显示比例",
                $"{previewScale:0.##}×（预览为磁盘 PNG 像素，与 Inspector 导入后可能略有差异；保存后 Reimport 即一致）");

            previewScale = Mathf.Min(MaxPreviewSize / textureWidth, MaxPreviewSize / textureHeight);
            previewScale = Mathf.Max(previewScale, 1f);
            float drawW = textureWidth * previewScale;
            float drawH = textureHeight * previewScale;

            Rect layoutRect = GUILayoutUtility.GetRect(drawW, drawH, GUILayout.Width(drawW), GUILayout.Height(drawH));
            previewRectValid = true;

            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawTextureTransparent(layoutRect, previewTexture, ScaleMode.StretchToFill);
                DrawRectOutline(layoutRect, new Color(0.35f, 0.35f, 0.35f, 1f));
                DrawSelectionOverlay(layoutRect);
                if (isDragging)
                {
                    Rect dragRect = PixelRectToScreenRect(
                        ClampSelection(PixelRectFromPoints(dragStartPixel, dragCurrentPixel)),
                        layoutRect);
                    EditorGUI.DrawRect(dragRect, new Color(0.2f, 0.55f, 1f, 0.35f));
                    DrawRectOutline(dragRect, new Color(0.2f, 0.75f, 1f, 0.95f));
                }
            }

            HandleTextureDragDrop(layoutRect, host);
            HandlePreviewInput(layoutRect, host);
        }

        private void HandleTextureDragDrop(Rect rect, EditorWindow host)
        {
            Event evt = Event.current;
            switch (evt.type)
            {
                case EventType.DragUpdated:
                case EventType.DragPerform:
                    break;
                default:
                    return;
            }

            if (!rect.Contains(evt.mousePosition))
            {
                return;
            }

            if (!TryExtractTextureFromDrag(out Texture2D texture, out string dragPath))
            {
                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                if (texture != null)
                {
                    TryLoadSource(texture, true);
                }
                else if (!string.IsNullOrEmpty(dragPath))
                {
                    Texture2D loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(dragPath);
                    if (loaded != null)
                    {
                        TryLoadSource(loaded, true);
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("图片操作", $"无法加载纹理：\n{dragPath}", "确定");
                    }
                }

                evt.Use();
                host.Repaint();
            }
            else
            {
                evt.Use();
            }
        }

        private static bool TryExtractTextureFromDrag(out Texture2D texture, out string assetPath)
        {
            texture = null;
            assetPath = null;

            if (DragAndDrop.objectReferences != null)
            {
                foreach (UnityEngine.Object reference in DragAndDrop.objectReferences)
                {
                    if (reference is Texture2D tex)
                    {
                        texture = tex;
                        assetPath = AssetDatabase.GetAssetPath(tex);
                        return true;
                    }

                    if (reference is Sprite sprite && sprite.texture != null)
                    {
                        texture = sprite.texture;
                        assetPath = AssetDatabase.GetAssetPath(sprite);
                        if (string.IsNullOrEmpty(assetPath))
                        {
                            assetPath = AssetDatabase.GetAssetPath(sprite.texture);
                        }

                        return true;
                    }
                }
            }

            if (DragAndDrop.paths != null)
            {
                foreach (string path in DragAndDrop.paths)
                {
                    if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    assetPath = path.Replace('\\', '/');
                    return texture != null;
                }
            }

            return false;
        }

        private void HandlePreviewInput(Rect previewRect, EditorWindow host)
        {
            Event evt = Event.current;
            if (workingPixels == null || !previewRectValid)
            {
                return;
            }

            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            switch (evt.type)
            {
                case EventType.MouseDown:
                    if (evt.button == 0 && previewRect.Contains(evt.mousePosition))
                    {
                        GUIUtility.hotControl = controlId;
                        isDragging = true;
                        dragStartPixel = ScreenToPixel(evt.mousePosition, previewRect);
                        dragCurrentPixel = dragStartPixel;
                        evt.Use();
                        host.Repaint();
                    }

                    break;
                case EventType.MouseDrag:
                    if (isDragging && GUIUtility.hotControl == controlId)
                    {
                        dragCurrentPixel = ScreenToPixel(evt.mousePosition, previewRect);
                        evt.Use();
                        host.Repaint();
                    }

                    break;
                case EventType.MouseUp:
                    if (isDragging && GUIUtility.hotControl == controlId && evt.button == 0)
                    {
                        dragCurrentPixel = ScreenToPixel(evt.mousePosition, previewRect);
                        selectionPixels = ClampSelection(PixelRectFromPoints(dragStartPixel, dragCurrentPixel));
                        hasSelection = selectionPixels.width > 0f && selectionPixels.height > 0f;
                        isDragging = false;
                        GUIUtility.hotControl = 0;
                        evt.Use();
                        host.Repaint();
                    }

                    break;
            }
        }

        private void ClearSelectionPixels()
        {
            if (workingPixels == null || !hasSelection)
            {
                return;
            }

            Rect r = ClampSelection(selectionPixels);
            int x0 = Mathf.RoundToInt(r.xMin);
            int y0 = Mathf.RoundToInt(r.yMin);
            int x1 = Mathf.RoundToInt(r.xMax) - 1;
            int y1 = Mathf.RoundToInt(r.yMax) - 1;

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    workingPixels[y * textureWidth + x] = Color.clear;
                }
            }

            hasUnsavedChanges = true;
            RebuildPreview();
        }

        private string DescribeSelectionQuadrant()
        {
            if (textureWidth <= 0 || textureHeight <= 0 || !hasSelection)
            {
                return string.Empty;
            }

            float centerX = selectionPixels.xMin + selectionPixels.width * 0.5f;
            float centerY = selectionPixels.yMin + selectionPixels.height * 0.5f;
            string vertical = centerY >= textureHeight * 0.55f ? "靠上" :
                centerY <= textureHeight * 0.45f ? "靠下" : "竖直中间";
            string horizontal = centerX <= textureWidth * 0.45f ? "靠左" :
                centerX >= textureWidth * 0.55f ? "靠右" : "水平中间";
            return horizontal + " + " + vertical + "（像素坐标原点在左下）";
        }

        private void SaveToSourceFile()
        {
            string assetPath = GetAssetPath();
            if (string.IsNullOrEmpty(assetPath) || workingPixels == null)
            {
                EditorUtility.DisplayDialog("图片操作", "无法保存：未加载有效的 PNG 资源。", "确定");
                return;
            }

            if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("图片操作", "当前仅支持保存为 PNG。", "确定");
                return;
            }

            if (!EditorUtility.DisplayDialog("保存到原图", $"将覆盖写入：\n{assetPath}\n\n确定？", "保存", "取消"))
            {
                return;
            }

            try
            {
                string outputPath = ToAbsolutePath(assetPath);
                WritePng(outputPath, textureWidth, textureHeight, workingPixels);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                hasUnsavedChanges = false;
                sourceTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                TryLoadSource(sourceTexture, false);
                EditorUtility.DisplayDialog("图片操作", "已保存。", "确定");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("图片操作", exception.Message, "确定");
            }
        }

        private void ReloadFromDisk()
        {
            TryLoadSource(sourceTexture, false);
        }

        private void TryLoadSource(Texture2D texture, bool confirmDiscardUnsaved)
        {
            if (texture == sourceTexture && workingPixels != null && previewTexture != null)
            {
                return;
            }

            if (confirmDiscardUnsaved && hasUnsavedChanges)
            {
                if (!EditorUtility.DisplayDialog("图片操作", "当前有未保存修改，加载新图将丢弃。继续？", "继续", "取消"))
                {
                    return;
                }
            }

            DestroyPreview();
            workingPixels = null;
            sourceTexture = texture;
            hasUnsavedChanges = false;
            hasSelection = false;
            selectionPixels = new Rect(0f, 0f, 0f, 0f);

            if (sourceTexture == null)
            {
                textureWidth = 0;
                textureHeight = 0;
                return;
            }

            string path = GetAssetPath();
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            try
            {
                workingPixels = LoadPixelsFromPngFile(path, out textureWidth, out textureHeight);
                RebuildPreview();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                workingPixels = null;
                EditorUtility.DisplayDialog("图片操作", exception.Message, "确定");
            }
        }

        private void RebuildPreview()
        {
            DestroyPreview();
            if (workingPixels == null || textureWidth <= 0 || textureHeight <= 0)
            {
                return;
            }

            previewTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false, false);
            previewTexture.filterMode = FilterMode.Bilinear;
            previewTexture.anisoLevel = 0;
            previewTexture.wrapMode = TextureWrapMode.Clamp;
            previewTexture.SetPixels(workingPixels);
            previewTexture.Apply(false, false);
        }

        private void DestroyPreview()
        {
            if (previewTexture != null)
            {
                UnityEngine.Object.DestroyImmediate(previewTexture);
                previewTexture = null;
            }
        }

        private string GetAssetPath()
        {
            if (sourceTexture == null)
            {
                return null;
            }

            string path = AssetDatabase.GetAssetPath(sourceTexture);
            return string.IsNullOrEmpty(path) ? null : path.Replace('\\', '/');
        }

        private Rect ClampSelection(Rect rect)
        {
            if (textureWidth <= 0 || textureHeight <= 0)
            {
                return new Rect(0f, 0f, 0f, 0f);
            }

            float xMin = Mathf.Clamp(Mathf.Min(rect.xMin, rect.xMax), 0f, textureWidth);
            float xMax = Mathf.Clamp(Mathf.Max(rect.xMin, rect.xMax), 0f, textureWidth);
            float yMin = Mathf.Clamp(Mathf.Min(rect.yMin, rect.yMax), 0f, textureHeight);
            float yMax = Mathf.Clamp(Mathf.Max(rect.yMin, rect.yMax), 0f, textureHeight);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static Rect PixelRectFromPoints(Vector2 a, Vector2 b)
        {
            float xMin = Mathf.Min(a.x, b.x);
            float xMax = Mathf.Max(a.x, b.x);
            float yMin = Mathf.Min(a.y, b.y);
            float yMax = Mathf.Max(a.y, b.y);
            int px0 = Mathf.FloorToInt(xMin);
            int py0 = Mathf.FloorToInt(yMin);
            int px1 = Mathf.CeilToInt(xMax);
            int py1 = Mathf.CeilToInt(yMax);
            return Rect.MinMaxRect(px0, py0, px1, py1);
        }

        private Vector2 ScreenToPixel(Vector2 mousePosition, Rect previewRect)
        {
            float u = (mousePosition.x - previewRect.x) / previewRect.width;
            float v = 1f - (mousePosition.y - previewRect.y) / previewRect.height;
            float px = Mathf.Clamp(u * textureWidth, 0f, textureWidth);
            float py = Mathf.Clamp(v * textureHeight, 0f, textureHeight);
            return new Vector2(px, py);
        }

        private void DrawSelectionOverlay(Rect previewRect)
        {
            if (!hasSelection || selectionPixels.width <= 0f || selectionPixels.height <= 0f)
            {
                return;
            }

            Rect screenRect = PixelRectToScreenRect(selectionPixels, previewRect);
            EditorGUI.DrawRect(screenRect, new Color(1f, 0.25f, 0.1f, 0.28f));
            DrawRectOutline(screenRect, new Color(1f, 0.45f, 0.1f, 0.95f));
        }

        private Rect PixelRectToScreenRect(Rect pixels, Rect preview)
        {
            float sx = preview.width / textureWidth;
            float sy = preview.height / textureHeight;
            float x = preview.x + pixels.xMin * sx;
            float y = preview.y + (textureHeight - pixels.yMax) * sy;
            float w = pixels.width * sx;
            float h = pixels.height * sy;
            return new Rect(x, y, w, h);
        }

        private static void DrawRectOutline(Rect rect, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 1f, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
        }

        private static Color[] LoadPixelsFromPngFile(string assetPath, out int width, out int height)
        {
            string filePath = ToAbsolutePath(assetPath);
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("找不到图片文件", filePath);
            }

            byte[] bytes = File.ReadAllBytes(filePath);
            var loader = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            try
            {
                if (!loader.LoadImage(bytes))
                {
                    throw new InvalidOperationException("无法解码 PNG 文件。");
                }

                width = loader.width;
                height = loader.height;
                return loader.GetPixels();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(loader);
            }
        }

        private static void WritePng(string filePath, int width, int height, Color[] pixels)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            try
            {
                texture.SetPixels(pixels);
                texture.Apply(false, false);
                File.WriteAllBytes(filePath, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static string ToAbsolutePath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return path;
            }

            if (Path.IsPathRooted(path))
            {
                return Path.GetFullPath(path);
            }

            return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), path));
        }
    }
}