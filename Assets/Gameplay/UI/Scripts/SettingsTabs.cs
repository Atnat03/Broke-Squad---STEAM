using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay.UI.Scripts
{
    public class SettingsTabs : MonoBehaviour
    {
        [System.Serializable]
        public class Tab
        {
            public Button button;
            public GameObject panel;
        }
        
        [SerializeField] private Tab[] tabs;
        
        [Header("Button Colors")]
        [SerializeField] private Color selectedColor;
        [SerializeField] private Color normalColor;
        
        [Header("Text Colors")]
        [SerializeField] private Color selectedTextColor;
        [SerializeField] private Color normalTextColor;

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                tabs[i].button.onClick.AddListener(()=>SelectTab(idx));
            }
        }

        private void OnEnable()
        {
            SelectTab(0);
        }

        private void SelectTab(int index)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                bool selected = i == index;
                
                tabs[i].panel.SetActive(selected);
                tabs[i].button.image.color = selected ? selectedColor : normalColor;
                
                TextMeshProUGUI text = tabs[i].button.GetComponentInChildren<TextMeshProUGUI>();
                if(text != null) text.color = selected ? selectedTextColor : normalTextColor;
                
            }
        }
    }
}