using UnityEngine;

namespace Gameplay.UI
{
    [CreateAssetMenu(menuName = "UI/Dialogue")]
    public class DialogueData : ScriptableObject
    {
        public string Key;
        [TextArea] public string[] Lines;
    }
}