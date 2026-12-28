using System;
using Bus;
using Gameplay.PlayerData;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace SFX_Manage
{
    public class AudioSettingsMenu : MonoBehaviour
    {
        [Serializable]
        private class ChannelUI
        {
            public string exposedParam;
            public Slider slider;
            public Toggle muteToggle;
            public TextMeshProUGUI volumeText;
            
            [NonSerialized] public ChannelData data;
        }
        
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private ChannelUI[] channels;
        

        private void Start()
        {
            foreach (ChannelUI ui in channels)
            {
                ChannelUI c = ui; 

                c.data = PlayerSettingsStoring.GetChannel(c.exposedParam);

                if (c.slider != null)
                {
                    c.slider.minValue = 0f;
                    c.slider.maxValue = 1f;
                    c.slider.SetValueWithoutNotify(c.data.volume);
                    c.slider.onValueChanged.AddListener(v => { c.data.volume = v; Apply(c); });
                }

                if (c.muteToggle != null)
                {
                    c.muteToggle.SetIsOnWithoutNotify(c.data.muted);
                    c.muteToggle.onValueChanged.AddListener(m => { c.data.muted = m; Apply(c); });
                }

                Apply(c);
            }
        }

        private void Apply(ChannelUI c)
        {
            float dB = c.data.muted ? -80f : Mathf.Log10(Mathf.Clamp(c.data.volume, 0.0001f, 1f)) * 20f;
            mixer.SetFloat(c.exposedParam, dB);

            if (c.volumeText != null)
                c.volumeText.text = $"{Mathf.RoundToInt(c.data.volume * 100)}%";
        }

        private void OnDisable() => PlayerSettingsStoring.Save();
    }
}