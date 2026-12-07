using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gameplay.Controller
{
    public class AgentVision : NetworkBehaviour
    {
        [SerializeField] private PlayerInput _playerInput;
        [SerializeField] Volume visionVolume;
        [SerializeField] UniversalRendererData rendererData;
        [SerializeField] string featureName = "AgentVisionHighlight";
        [SerializeField, Min(0.01f)] private float fadeDuration = 0.2f;
        [SerializeField] private AgentVisionPings _pings;

        ScriptableRendererFeature highlightFeature;
        bool active;
        float weight;   

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;

            highlightFeature = rendererData.rendererFeatures.Find(f => f != null && f.name == featureName);
            if (highlightFeature == null)
                Debug.LogWarning($"Renderer feature '{featureName}' not found. Check the exact name.");

            _playerInput.OnStartShowOtherPlayer += StartVision;
            _playerInput.OnEndShowOtherPlayer += EndVision;

            weight = 0f;
            Apply();
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner) return;

            _playerInput.OnStartShowOtherPlayer -= StartVision;
            _playerInput.OnEndShowOtherPlayer -= EndVision;

            active = false;
            weight = 0f;
            Apply();
        }

        void StartVision() => SetVision(true);
        void EndVision() => SetVision(false);

        public void SetVision(bool on)
        {
            active = on;
            if (_pings != null) _pings.SetVisible(on);
        }

        void Update()
        {
            if (!IsOwner) return;

            float target = active ? 1f : 0f;
            if (Mathf.Approximately(weight, target)) return;

            weight = Mathf.MoveTowards(weight, target, Time.unscaledDeltaTime / fadeDuration);
            Apply();
        }

        void Apply()
        {
            if (visionVolume != null) visionVolume.weight = weight;
            if (highlightFeature != null) highlightFeature.SetActive(weight > 0f);
        }
    }
}