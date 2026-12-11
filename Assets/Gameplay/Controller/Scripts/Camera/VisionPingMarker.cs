using UnityEngine;

namespace Gameplay.Controller
{
    public class VisionPingMarker : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _icon;
        [SerializeField] private bool _faceCamera = true;

        private Collider _targetCol;
        private Transform _target;
        private Vector3 _offset;
        private Camera _cam;

        public void Init(Transform target, Sprite icon, Vector3 offset, Camera cam, float size = 1)
        {
            transform.localScale = new Vector3(size, size, size);
            _target = target;
            _targetCol = target.GetComponent<Collider>();
            _offset = offset;
            _cam = cam;
            _icon.sprite = icon;
            PlacePing();
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            PlacePing();

            if (_faceCamera && _cam != null)
                transform.rotation = _cam.transform.rotation;
        }

        private void PlacePing()
        {
            if (_target == null || _cam == null) return;

            Vector3 pos = _targetCol != null ? new Vector3(_targetCol.bounds.center.x, _targetCol.bounds.max.y, _targetCol.bounds.center.z) : _target.position;

            transform.position = pos + _offset;
        }
    }
}