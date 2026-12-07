using System.Collections.Generic;
using Gameplay.Items;
using UnityEngine;

namespace Gameplay.Controller
{
    public class AgentVisionPings : MonoBehaviour
    {
        [SerializeField] private VisionPingMarker _markerPrefab;
        [SerializeField] private Camera _cam;
        [SerializeField] private Vector3 _offset = new(0f, 0.3f, 0f);
    
        private readonly Dictionary<ItemPickup, VisionPingMarker> _active = new();
        private readonly Stack<VisionPingMarker> _pool = new();
        private bool _visible;
    
        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
    
            if (visible)
            {
                ItemPickup.VisionItemAdded += AddMarker;
                ItemPickup.VisionItemRemoved += RemoveMarker;
    
                foreach (var item in ItemPickup.VisionItems)
                    AddMarker(item);
            }
            else
            {
                ItemPickup.VisionItemAdded -= AddMarker;
                ItemPickup.VisionItemRemoved -= RemoveMarker;
    
                foreach (var marker in _active.Values)
                {
                    marker.gameObject.SetActive(false);
                    _pool.Push(marker);
                }
                _active.Clear();
            }
        }
    
        private void AddMarker(ItemPickup item)
        {
            if (item == null || _active.ContainsKey(item)) return;
    
            var marker = _pool.Count > 0 ? _pool.Pop() : Instantiate(_markerPrefab, transform);
            marker.transform.SetParent(null); 
            marker.gameObject.SetActive(true);
            marker.Init(item.transform, item.Instance.Data.Icon, _offset, _cam);
    
            _active[item] = marker;
        }
    
        private void RemoveMarker(ItemPickup item)
        {
            if (!_active.TryGetValue(item, out var marker)) return;
    
            marker.gameObject.SetActive(false);
            _pool.Push(marker);
            _active.Remove(item);
        }
    
        private void OnDisable() => SetVisible(false);
    }
}
