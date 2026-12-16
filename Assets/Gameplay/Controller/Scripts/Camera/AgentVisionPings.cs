using System.Collections.Generic;
using Gameplay.Items;
using Gameplay.LD;
using UnityEngine;

namespace Gameplay.Controller
{
    public class AgentVisionPings : MonoBehaviour
    {
        [SerializeField] private VisionPingMarker _markerPrefab;
        [SerializeField] private Camera _cam;
        [SerializeField] private Vector3 _offset = new(0f, 0.3f, 0f);

        private readonly Dictionary<ItemPickup, VisionPingMarker> _active = new();
        private readonly Dictionary<InteractTrigger, VisionPingMarker> _activeTriggers = new();
        private readonly Dictionary<LDElement, List<InteractTrigger>> _triggersByElement = new();
        private readonly Stack<VisionPingMarker> _pool = new();
        private readonly List<InteractTrigger> _tmpTriggers = new();
        private bool _visible;

        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;

            if (visible)
            {
                ItemPickup.VisionItemAdded += AddMarker;
                ItemPickup.VisionItemRemoved += RemoveMarker;

                LDElement.VisionLdElementAdded += AddMarker;
                LDElement.VisionLdElementRemoved += RemoveMarker;

                foreach (var item in ItemPickup.VisionItems)
                    AddMarker(item);

                foreach (var element in LDElement.VisionLdElements)
                    AddMarker(element);
            }
            else
            {
                ItemPickup.VisionItemAdded -= AddMarker;
                ItemPickup.VisionItemRemoved -= RemoveMarker;

                LDElement.VisionLdElementAdded -= AddMarker;
                LDElement.VisionLdElementRemoved -= RemoveMarker;

                foreach (var marker in _active.Values) ReleaseMarker(marker);
                foreach (var marker in _activeTriggers.Values) ReleaseMarker(marker);

                _active.Clear();
                _activeTriggers.Clear();
                _triggersByElement.Clear();
            }
        }

        #region Items
        private void AddMarker(ItemPickup item)
        {
            if (item == null || _active.ContainsKey(item) || !item.Instance.Data.ShowPingOnVision) return;

            var marker = GetMarker();
            marker.Init(item.transform, item.Instance.Data.Icon, _offset, _cam);
            _active[item] = marker;
        }

        private void RemoveMarker(ItemPickup item)
        {
            if (!_active.TryGetValue(item, out var marker)) return;

            ReleaseMarker(marker);
            _active.Remove(item);
        }
        #endregion

        #region LD Elements
        private void AddMarker(LDElement element)
        {
            if (element == null || _triggersByElement.ContainsKey(element)) return;
            
            _tmpTriggers.Clear();
            element.GetComponentsInChildren(true, _tmpTriggers);

            var created = new List<InteractTrigger>();
            foreach (var trigger in _tmpTriggers)
            {
                var data = trigger.ItemNeedData;
                if (data == null || data.Icon == null) continue;  
                
                if (_activeTriggers.ContainsKey(trigger)) continue;

                var marker = GetMarker();
                marker.Init(trigger.PingAnchor, data.Icon, _offset, _cam);
                _activeTriggers[trigger] = marker;
                created.Add(trigger);
            }
            
            _triggersByElement[element] = created;
        }

        private void RemoveMarker(LDElement element)
        {
            if (element == null || !_triggersByElement.TryGetValue(element, out var triggers)) return;

            foreach (var trigger in triggers)
            {
                if (_activeTriggers.TryGetValue(trigger, out var marker))
                {
                    ReleaseMarker(marker);
                    _activeTriggers.Remove(trigger);
                }
            }
            _triggersByElement.Remove(element);
        }
        #endregion

        #region Pool
        private VisionPingMarker GetMarker()
        {
            var marker = _pool.Count > 0 ? _pool.Pop() : Instantiate(_markerPrefab, transform);
            marker.transform.SetParent(null);
            marker.gameObject.SetActive(true);
            return marker;
        }

        private void ReleaseMarker(VisionPingMarker marker)
        {
            if (marker == null) return;
            marker.gameObject.SetActive(false);
            _pool.Push(marker);
        }
        #endregion

        private void OnDisable() => SetVisible(false);
    }
}