using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WyrmTavern.FerryLanding.Editor
{
    [CustomEditor(typeof(HallServiceDoor))]
    public sealed class HallServiceDoorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("autoCloseDelaySeconds"), new GUIContent("自动关门（秒）"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("destinationPortal"), new GUIContent("房间入口"));
            serializedObject.ApplyModifiedProperties();

            var door = (HallServiceDoor)target;
            EditorGUILayout.LabelField("当前门态", door.IsOpen ? "开启" : "关闭");
            if (GUILayout.Button(door.IsOpen ? "关门" : "开门"))
                Toggle(door);
        }

        [MenuItem("CONTEXT/HallServiceDoor/切换开关状态")]
        private static void ToggleFromMenu(MenuCommand command) => Toggle((HallServiceDoor)command.context);

        private static void Toggle(HallServiceDoor door)
        {
            if (!Application.isPlaying)
                Undo.RegisterFullObjectHierarchyUndo(door.gameObject, "切换房门状态");
            door.SetOpen(!door.IsOpen);
            if (!Application.isPlaying)
                EditorSceneManager.MarkSceneDirty(door.gameObject.scene);
        }
    }
}
