using System.Collections;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.LD
{
    public enum DoorMode { Toggle, Open, Close }

    public enum FaceAxis { Forward, Right, Up }

    public class OpenDoorEffect : LDEffectModule
    {
        [SerializeField] private DoorMode _mode;
        [SerializeField] private FaceAxis _faceAxis = FaceAxis.Right;
        [SerializeField] private bool _invertSide;
        [SerializeField] private OcclusionPortal _occlusionPortal;
        Coroutine _occlusionCullingRoutine;
        
        [Header("SFX")] 
        [SerializeField, SoundName] private string _openSFX;
        [SerializeField, SoundName] private string _closeSFX;

        private Transform Ref => Context.Element.transform;

        private bool IsOpen => Context.HasFlag(LDFlag.OpenFront) || Context.HasFlag(LDFlag.OpenBack);

        private Vector3 FaceNormal => _faceAxis switch
        {
            FaceAxis.Right => Ref.right,
            FaceAxis.Up => Ref.up,
            _ => Ref.forward
        };
        
        public override void Activate(LDActivation activation)
        {
            switch (_mode)
            {
                case DoorMode.Toggle:
                    Toggle(activation);
                    break;
                case DoorMode.Open:
                    Open(activation);
                    break;
                case DoorMode.Close:
                    Close();
                    break;
            }
        }

        private void Toggle(LDActivation activation)
        {
            if (IsOpen) Close();
            else Open(activation);
        }

        private void Close()
        {
            Context.SetFlag(LDFlag.OpenFront, false);
            Context.SetFlag(LDFlag.OpenBack, false);

            ReplicateCloseSoundRpc();
            DisableOcclusionPortalRpc();
        }

        private void Open(LDActivation activation)
        {
            int side = GetSide(activation);

            if(side > 0)
            {
                Context.SetFlag(LDFlag.OpenFront, true);
                Context.SetFlag(LDFlag.OpenBack, false);
            }
            else
            {
                Context.SetFlag(LDFlag.OpenBack, true);
                Context.SetFlag(LDFlag.OpenFront, false);
            }

            ReplicateOpenSoundRpc();
            ActivateOcclusionPortalRpc();
        }

        private int GetSide(LDActivation activation)
        {
            if (!activation.TryGetInstigator(out var player)) return 1;

            Vector3 toPlayer = player.transform.position - Ref.position;
            toPlayer.y = 0f;

            int side = Vector3.Dot(FaceNormal, toPlayer) >= 0f ? 1 : -1;
            return _invertSide ? -side : side;
        }

        [Rpc(SendTo.Everyone)]
        private void ActivateOcclusionPortalRpc()
        {
            if(_occlusionCullingRoutine != null)
                StopCoroutine(_occlusionCullingRoutine);
            
            if (_occlusionPortal != null)
                _occlusionPortal.open = true;
        }
        
        [Rpc(SendTo.Everyone)]
        private void DisableOcclusionPortalRpc()
        {
            if (_occlusionPortal != null)
            {
                if(_occlusionCullingRoutine != null)
                    StopCoroutine(_occlusionCullingRoutine);
                
                _occlusionCullingRoutine = StartCoroutine(BufferOcclusionCulling());
            }
        }

        private IEnumerator BufferOcclusionCulling()
        {
            yield return new WaitForSeconds(0.5f);
            
            _occlusionPortal.open = false;

            _occlusionCullingRoutine = null;
        }
        
        [Rpc(SendTo.Everyone)]private void ReplicateOpenSoundRpc() => InvokeEvent(new OnPlaySoundEvent{SoundName = _openSFX, Position = transform.position});
        [Rpc(SendTo.Everyone)]private void ReplicateCloseSoundRpc() => InvokeEvent(new OnPlaySoundEvent{SoundName = _closeSFX, Position = transform.position});
    }
}