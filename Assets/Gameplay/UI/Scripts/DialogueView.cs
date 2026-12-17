using Bus;
using TMPro;
using Unity.Collections;
using UnityEngine;

namespace Gameplay.UI
{
    public struct OnDialogueShow_EVENT
    {
        public FixedString128Bytes KeyEvent;
    }

    public struct OnDialogueNext_EVENT
    {
        public FixedString128Bytes KeyEvent;
    }
    
    [CreateAssetMenu(menuName = "Gameplay/Dialogue")]
    public class DialogueData : ScriptableObject
    {
        public string Key;
        [TextArea] public string[] Lines;
    }
    
    public class DialogueView : NetworkBusListener
    {
        [SerializeField] private Animator animator;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private DialogueData[] dialogues;

        private DialogueData _current;
        private int _index;

        private void OnEnable()
        {
            ListenToEvent<OnDialogueShow_EVENT>(Show);
            ListenToEvent<OnDialogueNext_EVENT>(Next);
        }

        private void Show(OnDialogueShow_EVENT data)
        {
            var key = data.KeyEvent.ToString();
            var dialogue = System.Array.Find(dialogues, d => d.Key == key);
            if (dialogue == null || dialogue.Lines.Length == 0) return;
            _current = dialogue;
            _index = 0;
            label.text = _current.Lines[0];
            animator.SetBool("IsOpen", true);
        }

        private void Next(OnDialogueNext_EVENT data)
        {
            if (_current == null || data.KeyEvent.ToString() != _current.Key) return;

            _index++;
            if (_index >= _current.Lines.Length)
            {
                _current = null;
                animator.SetBool("IsOpen", false);
                return;
            }

            label.text = _current.Lines[_index];
            animator.SetTrigger("Next");
        }
    }
}

