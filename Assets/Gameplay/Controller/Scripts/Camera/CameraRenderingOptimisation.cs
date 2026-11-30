using System;
using Bus;
using UnityEngine;

namespace Gameplay.Controller
{
    public class CameraRenderingOptimisation : MonoBusListener
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private LayerMask _layerMask;
        [SerializeField] private float _distanceOffset = 2f;
        [SerializeField] private float _maxDistance = 30f;
        RaycastHit _hit;
        
        public void LateUpdate()
        {
            if (Physics.Raycast(_camera.transform.position, _camera.transform.forward, out _hit, 10000, _layerMask))
            {
                Debug.DrawLine(_camera.transform.position, _hit.point, Color.red);

                float distance = (_hit.point - _camera.transform.position).magnitude;
                
                if(distance < _maxDistance)
                    _camera.farClipPlane = distance + _distanceOffset;
                return;
            }
            
            _camera.farClipPlane = _maxDistance;
        }
    }
}