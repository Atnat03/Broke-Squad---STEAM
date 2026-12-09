using UnityEngine;

namespace Gameplay.LD.Proto5.Scripts
{
    public class LockdownDoorLock : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private LDElement _door;
        [SerializeField] private bool _closeDoor = true;

        private static readonly int Locked = Animator.StringToHash("Locked");

        public void Lock() => SetLocked(true);
        public void Unlock() => SetLocked(false);

        private void SetLocked(bool locked)
        {
            _animator.SetBool(Locked, locked);
            if (_door == null) return;

            foreach (var interact in _door.GetComponentsInChildren<InteractTrigger>(true))
                interact.gameObject.SetActive(!locked);

            if (locked && _closeDoor)
            {
                _door.SetFlag(LDFlag.OpenFront, false);
                _door.SetFlag(LDFlag.OpenBack, false);
            }
        }
    }
}
