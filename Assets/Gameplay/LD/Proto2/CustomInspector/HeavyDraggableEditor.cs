#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Gameplay.Items;

[CustomEditor(typeof(HeavyDraggable))]
public class HeavyDraggableEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);

        HeavyDraggable draggable = (HeavyDraggable)target;

        if (GUILayout.Button("Find All DragHandles In Children", GUILayout.Height(40),GUILayout.ExpandWidth(true)))
        {
            Undo.RecordObject(draggable, "Find DragHandles");

            var handles = draggable.GetComponentsInChildren<DragHandle>(true);

            var serializedObject = new SerializedObject(draggable);
            SerializedProperty handlesProperty = serializedObject.FindProperty("handles");

            handlesProperty.arraySize = handles.Length;

            for (int i = 0; i < handles.Length; i++)
            {
                handlesProperty.GetArrayElementAtIndex(i).objectReferenceValue = handles[i];
            }

            serializedObject.ApplyModifiedProperties();

            EditorUtility.SetDirty(draggable);
        }
    }
}

#endif