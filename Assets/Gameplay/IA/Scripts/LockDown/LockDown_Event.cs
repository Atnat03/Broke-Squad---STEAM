using Unity.Collections;

namespace Gameplay.IA
{
    public struct OnLockDownStart_EVENT
    {
        public FixedString128Bytes Message;
        public int ColorId;
        public bool isGoal;
    }
    
    public struct OnLockDownEnd_EVENT{}
}