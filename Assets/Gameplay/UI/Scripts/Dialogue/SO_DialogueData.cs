using System;
using UnityEngine;

namespace Gameplay.UI
{
    [CreateAssetMenu(menuName = "UI/Dialogue")]
    public class SO_DialogueData : ScriptableObject
    {
        public string Key;
        public LinesDialogueData[] Lines;
        [SoundName] public string StartDialogueSound;
        [SoundName] public string EndDialogueSound;
    }

    [Serializable]
    public struct LinesDialogueData
    {
        [TextArea] public string Lines;
        [SoundName] public string LinesSound;
    }
}