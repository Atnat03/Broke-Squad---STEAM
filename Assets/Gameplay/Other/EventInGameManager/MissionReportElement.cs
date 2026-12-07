using Bus;
using TMPro;
using UnityEngine;

namespace Gameplay.Other
{
    public class MissionReportElement : MonoBusListener
    {
        [SerializeField] private TextMeshProUGUI _messageReport;
        [SerializeField] private TextMeshProUGUI _messageOrder;

        public void SetUp(string timer, string message)
        {
            _messageOrder.text = timer;
            _messageReport.text = message;
        }
    }
}