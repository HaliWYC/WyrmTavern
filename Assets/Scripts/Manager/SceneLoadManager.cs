using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using WyrmTavern.UI;

namespace WyrmTavern.Transition
{
    [DisallowMultipleComponent]
    public sealed class SceneLoadManager : Singleton<SceneLoadManager>
    {
        [SerializeField] private AssetReference startScene;

        private AssetReference currentReference;
        private string persistentGuid;
        private AsyncOperationHandle<SceneInstance> currentHandle;
        private FadePanel fade;

        public Scene CurrentLocation { get; private set; }
        public AssetReference PreviousLocation { get; private set; }
        public bool IsTransitioning { get; private set; }
        public static bool BlocksLocationInput => IsInitialized && Instance.IsTransitioning;
        public event Action<Scene> BeforeSceneUnload;
        public event Action<Scene> AfterSceneLoad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StartPlaySession() => ResetInstance();

        internal void Initialize(AssetReference persistent, Scene openScene, AssetReference openReference)
        {
            if (CurrentLocation.IsValid() || IsTransitioning) return;
            persistentGuid = persistent.AssetGUID;
            if (openScene.IsValid() && openScene.isLoaded && openReference != null)
            {
                CurrentLocation = openScene;
                currentReference = openReference;
                Notify(AfterSceneLoad, openScene);
                return;
            }

            if (!TryLoadScene(startScene))
                Debug.LogError("Persistent requires a valid starting location.", this);
        }

        /// <summary>Requests a gameplay location. Repeated requests during a transition are ignored.</summary>
        public bool TryLoadScene(AssetReference destination)
        {
            if (IsTransitioning || destination == null || !destination.RuntimeKeyIsValid() ||
                destination.AssetGUID == persistentGuid || destination.AssetGUID == currentReference?.AssetGUID)
                return false;

            IsTransitioning = true;
            StartCoroutine(ChangeScene(destination));
            return true;
        }

        public bool TryReturn() => TryLoadScene(PreviousLocation);

        private IEnumerator ChangeScene(AssetReference destination)
        {
            if (!fade) fade = FadePanel.Create(transform);
            try
            {
                yield return fade.FadeTo(1f);
                yield return LoadLocation(destination);
                yield return fade.FadeTo(0f);
            }
            finally
            {
                if (fade) fade.gameObject.SetActive(false);
                IsTransitioning = false;
            }

            if (currentReference != null && currentReference.AssetGUID == destination.AssetGUID)
                Notify(AfterSceneLoad, CurrentLocation);
        }

        private IEnumerator LoadLocation(AssetReference destination)
        {
            var incoming = Addressables.LoadSceneAsync(destination, LoadSceneMode.Additive);
            yield return incoming;
            if (incoming.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"Could not load location {destination.AssetGUID}: {incoming.OperationException}", this);
                Addressables.Release(incoming);
                yield break;
            }

            var nextScene = incoming.Result.Scene;
            bool hasPrevious = CurrentLocation.IsValid() && CurrentLocation.isLoaded;
            if (hasPrevious) Notify(BeforeSceneUnload, CurrentLocation);
            if (!SceneManager.SetActiveScene(nextScene))
            {
                yield return RemoveLocation(nextScene, incoming);
                yield break;
            }

            // Keep the current room and its state until the replacement has loaded successfully.
            if (hasPrevious)
            {
                yield return RemoveLocation(CurrentLocation, currentHandle);
                if (CurrentLocation.IsValid() && CurrentLocation.isLoaded)
                {
                    SceneManager.SetActiveScene(CurrentLocation);
                    yield return RemoveLocation(nextScene, incoming);
                    yield break;
                }
            }

            PreviousLocation = currentReference;
            CurrentLocation = nextScene;
            currentHandle = incoming;
            currentReference = destination;
        }

        private static IEnumerator RemoveLocation(Scene location, AsyncOperationHandle<SceneInstance> handle)
        {
            if (!handle.IsValid())
            {
                // A room opened directly in the editor has no Addressables load handle.
                yield return SceneManager.UnloadSceneAsync(location);
                yield break;
            }

            var unloading = Addressables.UnloadSceneAsync(handle, false);
            yield return unloading;
            if (unloading.Status != AsyncOperationStatus.Succeeded)
                Debug.LogError($"Could not unload location {location.name}: {unloading.OperationException}");
            Addressables.Release(unloading);
        }

        private static void Notify(Action<Scene> listeners, Scene scene)
        {
            if (listeners == null) return;
            foreach (Action<Scene> listener in listeners.GetInvocationList())
            {
                try { listener(scene); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
