using TMPro;
using UnityEngine;

namespace Gameplay.Other
{
    public class EventInGameDisplayer : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _messageText;

        public void SetUp(string message)
        {
            _messageText.text = message;
        }
    }
}