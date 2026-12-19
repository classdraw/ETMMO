using UnityEditor;
using UnityEngine;

namespace ET
{
    /// <summary>Project 内纹理编辑（清除选区、后续可扩展更多页签）。</summary>
    public sealed class ImageToolsWindow : EditorWindow
    {
        private static readonly string[] TabNames = { "清除选区颜色" };

        [SerializeField] private int selectedTab;
        [SerializeField] private ImageClearRegionTab clearRegionTab = new ImageClearRegionTab();

        [MenuItem("Tools/图片操作", false, 15)]
        public static void Open()
        {
            var window = GetWindow<ImageToolsWindow>(false, "图片操作", true);
            window.minSize = new Vector2(420, 560);
        }

        private void OnEnable()
        {
            clearRegionTab.OnEnable();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6f);
            selectedTab = GUILayout.Toolbar(selectedTab, TabNames);
            EditorGUILayout.Space(6f);

            switch (selectedTab)
            {
                case 0:
                    clearRegionTab.OnGUI(this);
                    break;
            }
        }

        private void OnDisable()
        {
            clearRegionTab.OnDisable();
        }
    }
}