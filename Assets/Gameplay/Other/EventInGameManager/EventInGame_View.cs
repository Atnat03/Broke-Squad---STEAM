using System.Collections;
using System.Collections.Generic;
using Bus;
using MyPrint;
using UnityEngine;

namespace Gameplay.Other
{
    public class EventInGame_View : MonoBusListener
    {
        [SerializeField] private Transform _parentSpawner;
        [SerializeField] private EventInGameDisplayer _displayPrefab;
        [SerializeField] private float _displayMessageTime = 2f;
        [SerializeField] private float _fadeInOutDuration = 0.25f;
        Queue<string> _messageQueue = new Queue<string>();
        
        void OnEnable()
        {
            ListenToEvent<OnWantToDisplayEIG_EVENT>(TryToDisplay);
        }

        void Start()
        {
            StartCoroutine(DisplayMessageRoutine());
        }

        private void TryToDisplay(OnWantToDisplayEIG_EVENT data)
        {
            ABPrint.Print("Trying to display event : " + data.Message.Value, ABColor.Pink);
            
            _messageQueue.Enqueue(data.Message.Value);
        }
        
        
        private IEnumerator DisplayMessageRoutine()
        {
            while (true)
            {
                if (_messageQueue.Count == 0)
                {
                    yield return null;
                    continue;
                }

                string newMessage = _messageQueue.Dequeue();

                EventInGameDisplayer e = Instantiate(_displayPrefab, _parentSpawner);
                e.SetUp(newMessage);

                CanvasGroup canvas = e.GetComponent<CanvasGroup>();

                float duration = _fadeInOutDuration;

                for (float t = 0; t < duration; t += Time.deltaTime)
                {
                    canvas.alpha = t / duration;
                    yield return null;
                }

                canvas.alpha = 1;

                yield return new WaitForSeconds(_displayMessageTime);

                for (float t = 0; t < duration; t += Time.deltaTime)
                {
                    canvas.alpha = 1 - (t / duration);
                    yield return null;
                }

                canvas.alpha = 0;

                Destroy(e.gameObject);
            }
        }

    }
}