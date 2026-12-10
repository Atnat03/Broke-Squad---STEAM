using Bus;
using Gameplay.Items;
using TMPro;
using UnityEngine;

namespace Gameplay.UI
{
    public struct OnKeyHole_EVENT
    {
        public bool wentIn;
    }
    public class PlayerKeyHoleView : MonoBusListener
    {
        [Header("UI")]
        [SerializeField] private GameObject _tooltipParent;
        [SerializeField] private TextMeshProUGUI _tooltipText;
        
        void Start()
        {
            _tooltipParent.SetActive(false);
            ListenToEvent<OnKeyHole_EVENT>(UpdateTooltip);
        }
        
        private void UpdateTooltip(OnKeyHole_EVENT e)
        {
            _tooltipParent.SetActive(e.wentIn);
            _tooltipText.text = "Press E to leave";
        }
    }
}