using System;
using System.Collections.Generic;
using ET;
using UnityEditor;
using UnityEngine;
//Object并非C#基础中的Object，而是 UnityEngine.Object
using Object = UnityEngine.Object;

//自定义ReferenceCollector类在界面中的显示与功能
[CustomEditor(typeof (ReferenceCollector))]
public class ReferenceCollectorEditor: Editor
{
    //输入在textfield中的字符串
    private string searchKey
	{
		get
		{
			return _searchKey;
		}
		set
		{
			if (_searchKey != value)
			{
				_searchKey = value;
				heroPrefab = referenceCollector.Get<Object>(searchKey);
			}
		}
	}

	private ReferenceCollector referenceCollector;

	private Object heroPrefab;

	private string _searchKey = "";

	private void DelNullReference()
	{
		var dataProperty = serializedObject.FindProperty("data");
		for (int i = dataProperty.arraySize - 1; i >= 0; i--)
		{
			var gameObjectProperty = dataProperty.GetArrayElementAtIndex(i).FindPropertyRelative("gameObject");
			if (gameObjectProperty.objectReferenceValue == null)
			{
				dataProperty.DeleteArrayElementAtIndex(i);
				EditorUtility.SetDirty(referenceCollector);
				serializedObject.ApplyModifiedProperties();
				serializedObject.UpdateIfRequiredOrScript();
			}
		}
	}

	private void OnEnable()
	{
        //将被选中的gameobject所挂载的ReferenceCollector赋值给编辑器类中的ReferenceCollector，方便操作
        referenceCollector = (ReferenceCollector) target;
	}

	public override void OnInspectorGUI()
	{
        //使ReferenceCollector支持撤销操作，还有Redo，不过没有在这里使用
        Undo.RecordObject(referenceCollector, "Changed Settings");
		serializedObject.Update();
		var dataProperty = serializedObject.FindProperty("data");
        //开始水平布局，如果是比较新版本学习U3D的，可能不知道这东西，这个是老GUI系统的知识，除了用在编辑器里，还可以用在生成的游戏中
		GUILayout.BeginHorizontal();
        //下面几个if都是点击按钮就会返回true调用里面的东西
		if (GUILayout.Button("添加引用"))
		{
            //添加新的元素，具体的函数注释
            // Guid.NewGuid().GetHashCode().ToString() 就是新建后默认的key
            AddReference(dataProperty, Guid.NewGuid().GetHashCode().ToString(), null);
		}
		if (GUILayout.Button("全部删除"))
		{
			referenceCollector.Clear();
		}
		if (GUILayout.Button("删除空引用"))
		{
			DelNullReference();
		}
		if (GUILayout.Button("排序"))
		{
			referenceCollector.Sort();
		}
		if (GUILayout.Button("角色骨骼"))
		{
			CollectBindBones(dataProperty);
		}
		EditorGUILayout.EndHorizontal();
		EditorGUILayout.BeginHorizontal();
        //可以在编辑器中对searchKey进行赋值，只要输入对应的Key值，就可以点后面的删除按钮删除相对应的元素
        searchKey = EditorGUILayout.TextField(searchKey);
        //添加的可以用于选中Object的框，这里的object也是(UnityEngine.Object
        //第三个参数为是否只能引用scene中的Object
        EditorGUILayout.ObjectField(heroPrefab, typeof (Object), false);
		if (GUILayout.Button("删除"))
		{
			referenceCollector.Remove(searchKey);
			heroPrefab = null;
		}
		GUILayout.EndHorizontal();
		EditorGUILayout.Space();

		var delList = new List<int>();
        SerializedProperty property;
        // 必须以 dataProperty.arraySize 为准，避免与 referenceCollector.data.Count 不同步导致 GetArrayElementAtIndex 越界
        for (int i = dataProperty.arraySize - 1; i >= 0; i--)
		{
			GUILayout.BeginHorizontal();
            //这里的知识点在ReferenceCollector中有说
            property = dataProperty.GetArrayElementAtIndex(i).FindPropertyRelative("key");
            property.stringValue = EditorGUILayout.TextField(property.stringValue, GUILayout.Width(150));
            property = dataProperty.GetArrayElementAtIndex(i).FindPropertyRelative("gameObject");
            property.objectReferenceValue = EditorGUILayout.ObjectField(property.objectReferenceValue, typeof(Object), true);
			if (GUILayout.Button("X"))
			{
                //将元素添加进删除list
				delList.Add(i);
			}
			GUILayout.EndHorizontal();
		}
		var eventType = Event.current.type;
        //在Inspector 窗口上创建区域，向区域拖拽资源对象，获取到拖拽到区域的对象
        if (eventType == EventType.DragUpdated || eventType == EventType.DragPerform)
		{
			// Show a copy icon on the drag
			DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

			if (eventType == EventType.DragPerform)
			{
				DragAndDrop.AcceptDrag();
				foreach (var o in DragAndDrop.objectReferences)
				{
					AddReference(dataProperty, o.name, o);
				}
			}

			Event.current.Use();
		}

        //遍历删除list，将其删除掉
		foreach (var i in delList)
		{
			dataProperty.DeleteArrayElementAtIndex(i);
		}
		serializedObject.ApplyModifiedProperties();
		serializedObject.UpdateIfRequiredOrScript();
	}

    //添加元素，具体知识点在ReferenceCollector中说了
    private void AddReference(SerializedProperty dataProperty, string key, Object obj)
	{
		int index = dataProperty.arraySize;
		dataProperty.InsertArrayElementAtIndex(index);
		var element = dataProperty.GetArrayElementAtIndex(index);
		element.FindPropertyRelative("key").stringValue = key;
		element.FindPropertyRelative("gameObject").objectReferenceValue = obj;
	}

	private void AddOrUpdateReference(SerializedProperty dataProperty, string key, Object obj)
	{
		for (int i = 0; i < dataProperty.arraySize; i++)
		{
			SerializedProperty element = dataProperty.GetArrayElementAtIndex(i);
			if (element.FindPropertyRelative("key").stringValue == key)
			{
				element.FindPropertyRelative("gameObject").objectReferenceValue = obj;
				return;
			}
		}
		AddReference(dataProperty, key, obj);
	}

	private void CollectBindBones(SerializedProperty dataProperty)
	{
		ReferenceBoneMarker[] markers = referenceCollector.GetComponentsInChildren<ReferenceBoneMarker>(true);
		if (markers.Length > 0)
		{
			foreach (ReferenceBoneMarker marker in markers)
			{
				if (marker == null)
				{
					continue;
				}

				string key = marker.ResolveKey();
				if (string.IsNullOrEmpty(key))
				{
					continue;
				}

				AddOrUpdateReference(dataProperty, key, marker.gameObject);
			}

			EditorUtility.SetDirty(referenceCollector);
			return;
		}

		Transform root = TryGetRootTransform(dataProperty);
		if (root == null)
		{
			return;
		}

		Transform boneParent = root.parent;
		if (boneParent == null)
		{
			EditorUtility.DisplayDialog("角色骨骼", "Root 必须有父节点，骨骼需与 Root 同级创建。", "确定");
			return;
		}

		foreach (ReferenceBindBoneKeyType boneType in Enum.GetValues(typeof(ReferenceBindBoneKeyType)))
		{
			if (boneType == ReferenceBindBoneKeyType.FromObjectName)
			{
				continue;
			}

			string boneName = boneType.ToString();
			Transform found = FindDirectBoneSibling(root, boneName);
			GameObject boneGo;
			if (found != null)
			{
				boneGo = found.gameObject;
			}
			else
			{
				boneGo = new GameObject(boneName);
				Undo.RegisterCreatedObjectUndo(boneGo, "Create BindBone");
				Undo.SetTransformParent(boneGo.transform, boneParent, "Create BindBone");
				boneGo.transform.localPosition = GetDefaultBoneLocalPosition(boneType);
				boneGo.transform.localRotation = Quaternion.identity;
				boneGo.transform.localScale = Vector3.one;
			}
			AddOrUpdateReference(dataProperty, boneName, boneGo);
		}
		EditorUtility.SetDirty(referenceCollector);
	}

	private Transform TryGetRootTransform(SerializedProperty dataProperty)
	{
		for (int i = 0; i < dataProperty.arraySize; i++)
		{
			SerializedProperty element = dataProperty.GetArrayElementAtIndex(i);
			if (element.FindPropertyRelative("key").stringValue != "Root")
			{
				continue;
			}

			Object rootRef = element.FindPropertyRelative("gameObject").objectReferenceValue;
			if (rootRef is GameObject rootGo)
			{
				return rootGo.transform;
			}

			if (rootRef is Component rootComponent)
			{
				return rootComponent.transform;
			}

			break;
		}

		Transform rootChild = referenceCollector.transform.Find("Root");
		if (rootChild != null)
		{
			return rootChild;
		}

		EditorUtility.DisplayDialog("角色骨骼", "请先在 ReferenceCollector 中配置 key 为 Root 的节点引用。", "确定");
		return null;
	}

	private static Vector3 GetDefaultBoneLocalPosition(ReferenceBindBoneKeyType boneType)
	{
		switch (boneType)
		{
			case ReferenceBindBoneKeyType.Head:
				return new Vector3(0f, 2f, 0f);
			case ReferenceBindBoneKeyType.Body:
				return new Vector3(0f, 1f, 0f);
			case ReferenceBindBoneKeyType.Foot:
				return new Vector3(0f, 0f, 0f);
			default:
				return Vector3.zero;
		}
	}

	/// <summary>
	/// 仅认与 Root 同级的直接兄弟节点，且名称须与骨骼 key 完全一致。
	/// </summary>
	private static Transform FindDirectBoneSibling(Transform root, string boneName)
	{
		Transform parent = root.parent;
		if (parent == null)
		{
			return null;
		}

		for (int i = 0; i < parent.childCount; i++)
		{
			Transform sibling = parent.GetChild(i);
			if (sibling == root)
			{
				continue;
			}

			if (sibling.name == boneName)
			{
				return sibling;
			}
		}

		return null;
	}
}
