using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TEngine.Editor.UI
{
    [System.Serializable]
    [CreateAssetMenu(menuName = "TEngine/ScriptGeneratorSetting", fileName = "ScriptGeneratorSetting")]
    public class ScriptGeneratorSetting : ScriptableObject
    {
        private static ScriptGeneratorSetting _instance;

        public static ScriptGeneratorSetting Instance
        {
            get
            {
                if (_instance == null)
                {
                    string[] guids = AssetDatabase.FindAssets("t:ScriptGeneratorSetting");
                    if (guids.Length >= 1)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                        _instance = AssetDatabase.LoadAssetAtPath<ScriptGeneratorSetting>(path);
                    }
                }
                return _instance;
            }
        }

        [SerializeField] private bool useBindComponent;

        // [FolderPath]
        // [LabelText("默认组件代码保存路径")]
        [SerializeField] private string genCodePath = "Assets/GameScripts/HotFix/GameLogic/UI/Gen";
        [SerializeField] private string impCodePath = "Assets/GameScripts/HotFix/GameLogic/UI";

        // [LabelText("绑定代码命名空间")]
        [SerializeField]
        private string _namespace = "GameLogic";

        // [LabelText("子组件名称(不会往下继续遍历)")]
        [SerializeField]
        private string _widgetName = "item";

        public bool UseBindComponent => useBindComponent;

        public string GenCodePath => genCodePath;
        public string ImpCodePath => impCodePath;

        public string Namespace => _namespace;

        public string WidgetName => _widgetName;

        public UIFieldCodeStyle CodeStyle = UIFieldCodeStyle.UnderscorePrefix;

        [SerializeField] private List<UIGenType> uiGenTypes = new List<UIGenType>()
        {
            new UIGenType("UIWindow", false),
            new UIGenType("UIWidget", false),
        };
        public List<UIGenType> UIGenTypes => uiGenTypes;

        public bool NullableEnable;

        [SerializeField] private List<ScriptGenerateRuler> scriptGenerateRule = CreateBuiltinScriptGenerateRules();

        public List<ScriptGenerateRuler> ScriptGenerateRule => scriptGenerateRule;

        /// <summary>新建 Setting、合并规则时共用的内置前缀表（与代码版本同步，不依赖旧 asset 是否已序列化）。</summary>
        private static List<ScriptGenerateRuler> CreateBuiltinScriptGenerateRules()
        {
            return new List<ScriptGenerateRuler>()
            {
                new ScriptGenerateRuler("m_go", UIComponentName.GameObject),
                new ScriptGenerateRuler("m_item", UIComponentName.GameObject),
                new ScriptGenerateRuler("m_tf", UIComponentName.Transform),
                new ScriptGenerateRuler("m_rect", UIComponentName.RectTransform),
                new ScriptGenerateRuler("m_text", UIComponentName.Text),
                new ScriptGenerateRuler("m_richText", UIComponentName.RichTextItem),
                new ScriptGenerateRuler("m_btn", UIComponentName.Button),
                new ScriptGenerateRuler("m_toggle", UIComponentName.Toggle),
                new ScriptGenerateRuler("m_img", UIComponentName.Image),
                new ScriptGenerateRuler("m_rimg", UIComponentName.RawImage),
                new ScriptGenerateRuler("m_scrollBar", UIComponentName.Scrollbar),
                new ScriptGenerateRuler("m_scroll", UIComponentName.ScrollRect),
                new ScriptGenerateRuler("m_loopList2", UIComponentName.LoopListView2),
                new ScriptGenerateRuler("m_loopList", UIComponentName.LayoutLoopList),
                new ScriptGenerateRuler("m_input", UIComponentName.InputField),
                new ScriptGenerateRuler("m_grid", UIComponentName.GridLayoutGroup),
                new ScriptGenerateRuler("m_hlay", UIComponentName.HorizontalLayoutGroup),
                new ScriptGenerateRuler("m_vlay", UIComponentName.VerticalLayoutGroup),
                new ScriptGenerateRuler("m_slider", UIComponentName.Slider),
                new ScriptGenerateRuler("m_group", UIComponentName.ToggleGroup),
                new ScriptGenerateRuler("m_curve", UIComponentName.AnimationCurve),
                new ScriptGenerateRuler("m_canvasGroup", UIComponentName.CanvasGroup),
                new ScriptGenerateRuler("m_tmp", UIComponentName.TextMeshProUGUI),
                new ScriptGenerateRuler("m_joystick", UIComponentName.JoystickCtrl),
            };
        }


        [MenuItem("TEngine/Create ScriptGeneratorSetting")]
        private static void CreateAutoBindGlobalSetting()
        {
            string[] paths = AssetDatabase.FindAssets("t:ScriptGeneratorSetting");
            if (paths.Length >= 1)
            {
                string path = AssetDatabase.GUIDToAssetPath(paths[0]);
                EditorUtility.DisplayDialog("警告", $"已存在ScriptGeneratorSetting，路径:{path}", "确认");
                return;
            }

            ScriptGeneratorSetting setting = CreateInstance<ScriptGeneratorSetting>();
            AssetDatabase.CreateAsset(setting, "Assets/Scripts/Editor/TEngine/Editor/UIScriptGenerator/ScriptGeneratorSetting.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static List<ScriptGenerateRuler> GetScriptGenerateRule()
        {
            List<ScriptGenerateRuler> builtin = CreateBuiltinScriptGenerateRules();

            if (Instance == null)
            {
                return builtin;
            }

            List<ScriptGenerateRuler> fromAsset = Instance.ScriptGenerateRule;
            if (fromAsset == null || fromAsset.Count == 0)
            {
                return builtin;
            }

            var merged = new List<ScriptGenerateRuler>(fromAsset.Count + builtin.Count);
            foreach (ScriptGenerateRuler r in fromAsset)
            {
                merged.Add(r);
            }

            foreach (ScriptGenerateRuler b in builtin)
            {
                bool exists = false;
                for (int i = 0; i < merged.Count; i++)
                {
                    if (string.Equals(merged[i].uiElementRegex, b.uiElementRegex, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    merged.Add(new ScriptGenerateRuler(b.uiElementRegex, b.componentName, b.isUIWidget));
                }
            }

            return merged;
        }

        /// <summary>按最长前缀匹配 UI 命名规则（例如 m_loopList2 优先于 m_loopList）。</summary>
        public static ScriptGenerateRuler FindBestMatchingRule(string objectName)
        {
            if (string.IsNullOrEmpty(objectName))
            {
                return null;
            }

            List<ScriptGenerateRuler> rules = GetScriptGenerateRule();
            ScriptGenerateRuler best = null;
            int bestLen = -1;
            for (int i = 0; i < rules.Count; i++)
            {
                ScriptGenerateRuler rule = rules[i];
                if (!objectName.StartsWith(rule.uiElementRegex, StringComparison.Ordinal))
                {
                    continue;
                }

                if (rule.uiElementRegex.Length > bestLen)
                {
                    best = rule;
                    bestLen = rule.uiElementRegex.Length;
                }
            }

            return best;
        }

        public static string GetUINameSpace()
        {
            if (Instance == null)
            {
                return string.Empty;
            }

            return Instance.Namespace;
        }

        public static UIFieldCodeStyle GetCodeStyle()
        {
            if (Instance == null)
            {
                return UIFieldCodeStyle.UnderscorePrefix;
            }

            return Instance.CodeStyle;
        }

        public static string GetGenCodePath() => Instance?.GenCodePath;
        public static string GetImpCodePath() => Instance?.ImpCodePath;

        public static string GetWidgetName()
        {
            if (Instance == null)
            {
                return string.Empty;
            }

            return Instance.WidgetName;
        }

        public static string GetPrefixNameByCodeStyle(UIFieldCodeStyle style)
        {
            return style switch
            {
                UIFieldCodeStyle.UnderscorePrefix => "_",
                UIFieldCodeStyle.MPrefix => "m_",
                _ => "m_"
            };
        }

        public static string GetUIComponentWithoutPrefixName(UIComponentName uiComponentName)
        {
            List<ScriptGenerateRuler> rules = GetScriptGenerateRule();
            for (int i = 0; i < rules.Count; i++)
            {
                ScriptGenerateRuler rule = rules[i];
                if (rule.componentName == uiComponentName)
                {
                    int underscore = rule.uiElementRegex.IndexOf("_", StringComparison.Ordinal);
                    if (underscore < 0)
                    {
                        return string.Empty;
                    }

                    return rule.uiElementRegex.Substring(underscore + 1);
                }
            }

            return string.Empty;
        }

        public static UIGenType GetUIGenType(string uiGenTypeName)
        {
            if (string.IsNullOrEmpty(uiGenTypeName))
            {
                return null;
            }
            if (Instance == null || Instance.UIGenTypes == null)
            {
                return null;
            }

            var tempList = Instance.UIGenTypes;
            for (int i = 0; i < tempList.Count; i++)
            {
                var uiGenType = tempList[i];

                if (string.Equals(uiGenTypeName, uiGenType.uiTypeName, StringComparison.Ordinal))
                {
                    return uiGenType;
                }
            }
            return null;
        }
    }
}