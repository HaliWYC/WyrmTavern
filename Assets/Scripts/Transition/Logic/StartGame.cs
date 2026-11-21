using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace WyrmTavern.Transition
{
    [DisallowMultipleComponent]
    public sealed class StartGame : MonoBehaviour
    {
        [SerializeField] private AssetReference persistent;

        private IEnumerator Start()
        {
            if (persistent == null || !persistent.RuntimeKeyIsValid())
            {
                Debug.LogError("Boot requires a Persistent scene reference.", this);
                yield break;
            }

            var boot = gameObject.scene;
            var entryScene = SceneManager.GetActiveScene();
            if (!SceneLoadManager.IsInitialized)
            {
                var loading = Addressables.LoadSceneAsync(persistent, LoadSceneMode.Additive);
                yield return loading;
                if (loading.Status != AsyncOperationStatus.Succeeded)
                {
                    Debug.LogError($"Could not load Persistent: {loading.OperationException}", this);
                    Addressables.Release(loading);
                    yield break;
                }

                if (!SceneLoadManager.IsInitialized)
                {
                    Debug.LogError("Persistent must contain SceneLoadManager.", this);
                    yield return Addressables.UnloadSceneAsync(loading);
                    yield break;
                }
            }

            var manager = SceneLoadManager.Instance;
            AssetReference openReference = null;
#if UNITY_EDITOR
            if (entryScene != boot && entryScene != manager.gameObject.scene)
                openReference = new AssetReference(UnityEditor.AssetDatabase.AssetPathToGUID(entryScene.path));
#endif
            manager.Initialize(persistent, entryScene, openReference);
            while (manager.IsTransitioning) yield return null;
            if (manager.CurrentLocation.IsValid())
                SceneManager.UnloadSceneAsync(boot);
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootDirectlyOpenedLocation()
        {
            // Use the same Boot configuration when testing a registered location on its own.
            var entry = SceneManager.GetActiveScene();
            if (entry.buildIndex == 0 || SceneManager.sceneCount != 1 || string.IsNullOrEmpty(entry.path))
                return;
            var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
            var guid = UnityEditor.AssetDatabase.AssetPathToGUID(entry.path);
            if (settings != null && settings.FindAssetEntry(guid, true) != null)
                SceneManager.LoadSceneAsync(0, LoadSceneMode.Additive);
        }
#endif
    }
}
