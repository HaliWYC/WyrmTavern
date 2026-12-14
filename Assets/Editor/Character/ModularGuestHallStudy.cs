using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using WyrmTavern.Character.Appearance;
using WyrmTavern.Characters;
using WyrmTavern.FerryLanding;
using WyrmTavern.Player;

namespace WyrmTavern.Character.Editor
{
    public static class ModularGuestHallStudy
    {
        private const string Menu = "Tools/Wyrm Tavern/Characters/大厅 · 猎人与老兵四向试镜";
        internal const string StudyName = "渡口来客四向试镜";

        [MenuItem(Menu, true)]
        private static bool CanShow() => Application.isPlaying &&
            SceneManager.GetActiveScene().path == "Assets/Scenes/FerryTavernEntranceView.unity";

        [MenuItem(Menu, false, 12)]
        public static void Toggle()
        {
            if (!CanShow()) return;
            var camera = Object.FindAnyObjectByType<ManagementMapCamera>();
            var existing = GameObject.Find(StudyName);
            if (existing)
            {
                var player = Object.FindAnyObjectByType<PlayerMovement>();
                if (camera && player) camera.Follow(player.transform);
                existing.SetActive(false);
                Object.Destroy(existing);
                return;
            }
            var hunter = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Character/HunterAppearance.prefab");
            var veteran = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Character/VeteranAppearance.prefab");
            if (!hunter || !veteran) throw new System.IO.FileNotFoundException("Ferry guest idle prefabs");
            var hunterDetails = CreateCharacter("Hunter");
            var veteranDetails = CreateCharacter("Veteran");
            var root = new GameObject(StudyName);
            root.transform.position = new Vector3(8.75f, 4.6f, 0f);
            if (camera) camera.Follow(root.transform);
            for (int i = 0; i < 4; i++)
            {
                var position = new Vector3(5.3f + 5.2f * (i % 2), 6f - 2.7f * (i / 2), 0);
                Place(hunter, hunterDetails, position, (CharacterIdleFacing)i);
                Place(veteran, veteranDetails, position + Vector3.right * 1.7f, (CharacterIdleFacing)i);
            }

            void Place(GameObject prefab, CharacterDetails character, Vector3 feet, CharacterIdleFacing facing)
            {
                var actor = Object.Instantiate(prefab, feet, Quaternion.identity, root.transform);
                actor.name = $"{character.DisplayName} {facing}";
                var view = actor.GetComponent<ModularCharacterIdle>();
                view.Bind(character);
                view.FaceDirection(facing);
            }
        }

        private static CharacterDetails CreateCharacter(string name)
        {
            string path = $"Assets/GameData/Character/FerryTavern/{name}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinitionDataSO>(path);
            if (!definition) throw new System.IO.FileNotFoundException(path);
            return definition.CreateCharacter();
        }
    }
}
