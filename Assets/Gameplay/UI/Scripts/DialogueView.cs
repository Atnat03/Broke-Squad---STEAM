using System.Collections;
using Bus;
using Gameplay.Other;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.UI
{
    public struct OnDialogueShow_EVENT
    {
        public FixedString128Bytes KeyEvent;
    }

    public struct OnDialogueNext_EVENT { }

    public struct OnFinishDialogue
    {
        public ulong ClientId;
    }
    
    public class DialogueView : MonoBusListener
    {
        [SerializeField] private Animator animator;
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private DialogueData[] dialogues;
        
        [SerializeField] private float speedText = 0.03f;

        private DialogueData _current;
        private int _index;

        private Coroutine _typingRoutine;
        private bool _isTyping;

        private void OnEnable()
        {
            ListenToEvent<OnDialogueShow_EVENT>(Show);
            ListenToEvent<OnStartTheGame>(_ => animator.gameObject.SetActive(false));
            ListenToEvent<OnDialogueNext_EVENT>(Next);
        }
        
        private void OnDisable()
        {
            StopTyping();
        }

        private void Show(OnDialogueShow_EVENT data)
        {
            animator.gameObject.SetActive(true);
            
            var key = data.KeyEvent;
            var dialogue = System.Array.Find(dialogues, d => d.Key == key);
            
            if (dialogue == null || dialogue.Lines.Length == 0) return;

            _current = dialogue;
            _index = 0;
            
            animator.SetBool("IsOpen", true);
            StartTyping(_current.Lines[_index]);
        }

        private void Next(OnDialogueNext_EVENT data)
        {
            if (_current == null)
            {
                Finish();
                return;
            }
            
            if (_isTyping)
            {
                CompleteTyping();
                return;
            }

            _index++;
            if (_index >= _current.Lines.Length)
            {
                Finish();
                
                return;
            }

            animator.SetTrigger("Next");
            StartTyping(_current.Lines[_index]);
        }

        private void Finish()
        {
            _current = null;
            label.text = "";
            animator.SetBool("IsOpen", false);

            InvokeEvent(new OnFinishDialogue
            {
                ClientId = NetworkManager.Singleton.LocalClientId,
            });
        }
        
        private void StartTyping(string text)
        {
            StopTyping();
            _typingRoutine = StartCoroutine(ShowText(text));
        }

        private void StopTyping()
        {
            if (_typingRoutine != null)
            {
                StopCoroutine(_typingRoutine);
                _typingRoutine = null;
            }

            _isTyping = false;
        }

        private void CompleteTyping()
        {
            StopTyping();
            label.maxVisibleCharacters = int.MaxValue;
            animator.SetBool("Talking", false);
        }

        private IEnumerator ShowText(string text)
        {
            _isTyping = true;
            animator.SetBool("Talking", true);
            
            label.text = text;
            label.maxVisibleCharacters = 0;
            label.ForceMeshUpdate();

            int total = label.textInfo.characterCount;
            var wait = new WaitForSeconds(speedText);

            for (int i = 1; i <= total; i++)
            {
                label.maxVisibleCharacters = i;
                yield return wait;
            }

            _isTyping = false;
            _typingRoutine = null;
            animator.SetBool("Talking", false);
        }
    }
}