using UnityEngine;

namespace Group07.Chains
{
    public sealed class MarketSceneBindings : MonoBehaviour
    {
        [SerializeField] private GameObject legacyBackdrop;

        public GameObject LegacyBackdrop => legacyBackdrop;
    }
}
