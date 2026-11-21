using UnityEngine;
using UnityEngine.AddressableAssets;

namespace WyrmTavern.Transition
{
    [DisallowMultipleComponent]
    public sealed class ScenePortal : MonoBehaviour
    {
        [SerializeField] private AssetReference destination;

        // These methods can be connected to a door or a UI button in the Inspector.
        public void Enter()
        {
            if (SceneLoadManager.IsInitialized)
                SceneLoadManager.Instance.TryLoadScene(destination);
        }

        public void Return()
        {
            if (SceneLoadManager.IsInitialized)
                SceneLoadManager.Instance.TryReturn();
        }
    }
}
