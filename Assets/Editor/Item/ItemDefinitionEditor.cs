using UnityEditor;
using UnityEngine;

namespace WyrmTavern.Items.Editor
{
    [CustomEditor(typeof(ItemDefinitionDataSO), true), CanEditMultipleObjects]
    public sealed class ItemDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("新物品的默认值", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("defaultQuality"),
                new GUIContent("默认品质", "新物品的品质。制作或掉落时可以为单件物品指定其他品质。"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("defaultQualityScore"),
                new GUIContent("默认成色", "同一品质内的成色，范围 0–100。修改款式仅影响之后创建的物品。"));
            EditorGUILayout.Space();
            DrawPropertiesExcluding(serializedObject, "m_Script", "defaultQuality", "defaultQualityScore");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
