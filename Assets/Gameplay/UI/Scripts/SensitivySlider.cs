using Bus;
using Gameplay.PlayerData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

struct SensitivityChange_EVENT
{
};

namespace Gameplay.UI.Scripts
{
    public class SensitivySlider : MonoBusListener
    {

        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text valueLabel; 

        private void Start()
        {
            slider.minValue = 0.1f;
            slider.maxValue = 3f;
            
            float saved = PlayerSettingsStoring.Data.mouseSensitivity;
            slider.SetValueWithoutNotify(saved);
            UpdateLabel(saved);
            slider.onValueChanged.AddListener(OnChanged);
        }
        
        private void OnDisable() => PlayerSettingsStoring.Save();

        protected override void OnDestroy()
        {
            slider.onValueChanged.RemoveListener(OnChanged);
            base.OnDestroy();
        }

        private void OnChanged(float v)
        {
            PlayerSettingsStoring.Data.mouseSensitivity = v;
            UpdateLabel(v);
            InvokeEvent(new SensitivityChange_EVENT());
        }

        private void UpdateLabel(float v)
        {
            if (valueLabel) valueLabel.text = v.ToString("0.00") + "x";
        }
    }
}