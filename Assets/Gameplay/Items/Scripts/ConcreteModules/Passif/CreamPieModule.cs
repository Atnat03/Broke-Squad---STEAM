using System;
using Gameplay.Controller;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.Items
{
    [Serializable]
    public class CreamPieModule : ItemModule, IPassif
    {
        public override string Emoji => "🥧";

        [SerializeField] private string _keyEvent = "CREAM_PIE_EVENT";

        [SerializeField] private float _timeStayOnScreen = 2f;
        [SerializeField] private Color _creamPieColor = Color.white;
        
        public void OnCollide(Collision collision, ItemPickup item)
        {
            if (collision.collider.TryGetComponent(out PlayerController player))
            {
                Context.SendEventTo(player.OwnerClientId, new OnModuleDoAction_EVENT
                {
                    KeyEvent = _keyEvent,
                    ClientId = player.OwnerClientId,
                    ValueF = _timeStayOnScreen,
                    Position = new Vector3(_creamPieColor.r, _creamPieColor.g, _creamPieColor.b),
                });
                
                item.GetComponent<NetworkObject>().Despawn();
            }
        }

        public void OnThrow(Rigidbody rb) { }
        public void OnStartHolding() { }
        public void OnStopHolding() { }
    }
}